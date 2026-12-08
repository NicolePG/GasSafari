using System;
using System.Collections;
using System.IO;
using System.Linq;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Modes;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GasSafari.UI
{
    // El jugador de Windows escribe el resultado en Player.log y devuelve 0 o 1.
    internal sealed class BuildModeSmokeTest
    {
        private const float LOAD_TIMEOUT = 90f;
        private const float RACE_TIMEOUT = 420f;
        private const float DAILY_TIMEOUT = 600f;
        private const float ENDLESS_METERS = 450f;
        private static readonly string[] TeamTracks = { "W1-3", "W2-2", "W4-1" };
        // M10-02: un solo minijuego de Fiesta con "party_<id>" (party_bump, party_relay, party_shot).
        private const string PARTY_SINGLE = "party_";
        private const int PARTY_GAMES = 8;

        private readonly string mode;
        private int errors;
        private string failure;

        private BuildModeSmokeTest(string mode) => this.mode = mode;

        public static IEnumerator Run(string mode) => new BuildModeSmokeTest(mode).Run();

        private IEnumerator Run()
        {
            Debug.Log($"SMOKE MODE inicio {mode}");
            Application.logMessageReceived += CountErrors;
            yield return WaitFor(() => Services.IsReady && GameCatalog.Instance != null &&
                SceneManager.GetActiveScene().name == SceneLoader.MENU_SCENE, LOAD_TIMEOUT);
            if (!Services.IsReady || GameCatalog.Instance == null || SceneManager.GetActiveScene().name != SceneLoader.MENU_SCENE)
            {
                failure = "los servicios o el menú inicial no cargaron";
            }
            else if (!PrepareCrew())
            {
                failure = "faltan datos para la tripulación de cuatro bots";
            }
            else
            {
                string save = Path.Combine(Application.temporaryCachePath, "smoke-" + Guid.NewGuid().ToString("N"), "save.json");
                Services.Progression.Initialize(new SaveSystem(save));
                string runMode = mode.StartsWith(PARTY_SINGLE) ? ProgressionRules.MODE_PARTY : mode;
                Services.Session.ModeId = runMode;
                Services.Session.RunMode = runMode;
                Services.TimeController.SetBaseScale(3f);
                UnityEngine.Random.InitState(903);
                yield return PlayMode();
            }

            Application.logMessageReceived -= CountErrors;
            if (failure == null && errors > 0)
                failure = $"el jugador registró {errors} errores";
            if (failure == null)
                Debug.Log($"SMOKE MODE OK {mode}");
            else
                Debug.LogError($"SMOKE MODE ERROR {mode}: {failure}");
            Application.Quit(failure == null ? 0 : 1);
        }

        private IEnumerator PlayMode()
        {
            var catalog = GameCatalog.Instance;
            if (mode.StartsWith(PARTY_SINGLE))
            {
                yield return PlayPartySingle(mode.Substring(PARTY_SINGLE.Length));
                yield break;
            }
            switch (mode)
            {
                case ProgressionRules.MODE_PARTY:
                    yield return PlayParty();
                    break;
                case ProgressionRules.MODE_TEAM_RACE:
                    var tracks = Array.ConvertAll(TeamTracks, catalog.FindLevel);
                    TeamRaceSeries.Reset();
                    if (tracks.Any(track => track == null || !track.raceCompatible) || !TeamRaceLauncher.Begin(tracks))
                    {
                        failure = "faltan pistas para la serie de Carrera por Equipos";
                        break;
                    }
                    while (!TeamRaceSeries.IsOver && failure == null)
                    {
                        yield return WaitForLevel(TeamRaceSeries.CurrentTrack);
                        if (!TeamRaceSeries.IsOver && failure == null)
                            TeamRaceLauncher.Next();
                    }
                    break;
                case ProgressionRules.MODE_DAILY:
                case ProgressionRules.MODE_ENDLESS:
                    if (mode == ProgressionRules.MODE_DAILY)
                    {
                        var date = FindDailyDate();
                        EndlessTrack.DateOverride = date;
                        Debug.Log($"SMOKE MODE diario fecha={DailyChallenge.DateKey(date)}");
                    }
                    else
                        EndlessTrack.SeedOverride = 4242;
                    if (EndlessLauncher.Play(mode))
                        yield return WaitForLevel(EndlessConfig.Instance.level);
                    else
                        failure = "no se pudo cargar el río procedural";
                    break;
                case ProgressionRules.MODE_MODIFIERS:
                    var config = ModesConfig.Instance;
                    var modifier = config != null ? Array.Find(config.modifiers, data => data.kind == ModifierKind.InfiniteGas) : null;
                    if (modifier == null)
                    {
                        failure = "falta el modificador Gas infinito";
                        break;
                    }
                    Services.Session.Modifiers.Add(modifier.id);
                    goto case ProgressionRules.MODE_MIRROR;
                case ProgressionRules.MODE_MIRROR:
                case ProgressionRules.MODE_TIME_TRIAL:
                    var level = catalog.FindLevel("W1-1");
                    SceneLoader.LoadLevel(level);
                    yield return WaitForLevel(level);
                    break;
                default:
                    failure = "usar time_trial, mirror, modifiers, party, party_bump, party_relay, party_shot, endless, daily o team_race";
                    break;
            }
        }

        private IEnumerator PlayParty()
        {
            int games = PartyCup.Order().Count;
            if (games != PARTY_GAMES || !PartyLauncher.StartTour())
            {
                failure = $"Fiesta necesita los {PARTY_GAMES} minijuegos";
                yield break;
            }

            for (int i = 0; i < games; i++)
            {
                yield return PlayPartyGame(PartyCup.Current, i + 1);
                if (failure != null)
                    yield break;
                if (i + 1 < games)
                    PartyLauncher.Next();
            }

            PartyLauncher.Next();
            yield return WaitFor(() => !SceneLoader.IsLoading && SceneManager.GetActiveScene().name == SceneLoader.MENU_SCENE, LOAD_TIMEOUT);
            if (SceneLoader.IsLoading || SceneManager.GetActiveScene().name != SceneLoader.MENU_SCENE)
                failure = "Fiesta terminó sin volver al ranking final";
        }

        private IEnumerator PlayPartySingle(string id)
        {
            var game = ModesConfig.Instance != null ? ModesConfig.Instance.FindPartyGame(id) : null;
            if (game == null || !game.implemented)
            {
                failure = $"no existe el minijuego {id}";
                yield break;
            }
            PartyCup.Reset();
            if (!PartyLauncher.Play(game))
            {
                failure = $"no se pudo cargar {id}";
                yield break;
            }
            yield return PlayPartyGame(game, 1);
        }

        // Espera a que el minijuego arranque con cuatro bots y llegue a los resultados con un puesto por jugador.
        private IEnumerator PlayPartyGame(PartyGameData game, int gamesPlayed)
        {
            bool Started() => PartyGameBase.Current != null && PartyGameBase.Current.Data == game &&
                PartyGameBase.Current.State == PartyState.Playing && !SceneLoader.IsLoading;
            yield return WaitFor(Started, LOAD_TIMEOUT);
            if (!Started() || !FourBots(PartyGameBase.Current.Players))
            {
                failure = $"no arrancó {game.id} con cuatro bots";
                yield break;
            }
            var active = PartyGameBase.Current;
            Debug.Log($"SMOKE MODE en juego party/{game.id}, bots={active.Players.Count}");
            yield return WaitFor(() => active != null && active.State == PartyState.Results, RACE_TIMEOUT);
            if (active == null || active.State != PartyState.Results || active.Ranks?.Length != 4 || PartyCup.GamesPlayed != gamesPlayed)
            {
                failure = $"faltan los resultados de {game.id}";
                yield break;
            }
            Debug.Log($"SMOKE MODE resultado party/{game.id} t={active.Elapsed:F1} s puestos={string.Join(",", active.Ranks)} puntajes={string.Join(",", active.Scores)}");
        }

        private IEnumerator WaitForLevel(LevelData level)
        {
            bool Started() => level != null && LevelManager.Current != null && LevelManager.Current.Data == level &&
                LevelManager.Current.State == LevelState.Running && !SceneLoader.IsLoading;
            yield return WaitFor(Started, LOAD_TIMEOUT);
            if (!Started() || !(ResultsController.ActiveMode is GameModeBase active) || active.ModeId != mode)
            {
                failure = $"no arrancó {level?.id ?? "el nivel"} en el modo solicitado";
                yield break;
            }

            var manager = LevelManager.Current;
            var teamRace = active as TeamRaceMode;
            int bots = manager.Avatars.Count + (teamRace != null ? teamRace.OrangeAvatars.Count : 0);
            if (bots != 4 || !FourBots(Services.Session.Players))
            {
                failure = $"{level.id} cargó con {bots} participantes";
                yield break;
            }

            var endless = active as EndlessMode;
            var chambers = endless != null ? manager.Raft.GetComponent<RaftChambers>() : null;
            int lastDamagedLives = -1;
            float end = Time.realtimeSinceStartup + (mode == ProgressionRules.MODE_DAILY ? DAILY_TIMEOUT : RACE_TIMEOUT);
            float nextLog = Time.realtimeSinceStartup + 30f;
            Debug.Log($"SMOKE MODE en juego {mode}/{level.id}, bots={bots}");
            while (manager != null && manager.State != LevelState.Results && Time.realtimeSinceStartup < end)
            {
                if (chambers != null && endless.Meters >= ENDLESS_METERS && manager.State == LevelState.Running &&
                    !chambers.IsSinking && lastDamagedLives != endless.Lives)
                {
                    lastDamagedLives = endless.Lives;
                    DamageChambers(chambers);
                    Debug.Log($"SMOKE MODE daño de prueba endless distancia={endless.Meters} vidas={lastDamagedLives}");
                }
                if (Time.realtimeSinceStartup >= nextLog)
                {
                    nextLog = Time.realtimeSinceStartup + 30f;
                    var position = manager.Raft.transform.position;
                    Debug.Log($"SMOKE MODE progreso {mode}/{level.id} t={manager.Timer.Total:F1} s balsa=({position.x:F0},{position.z:F0})");
                }
                yield return null;
            }

            var results = teamRace == null ? Object.FindFirstObjectByType<ResultsController>() : null;
            if (manager == null || manager.State != LevelState.Results ||
                (teamRace != null ? teamRace.Winner < 0 : results?.Results?.RunMode != mode))
            {
                failure = $"faltan los resultados de {level.id}";
                yield break;
            }
            Debug.Log($"SMOKE MODE resultado {mode}/{level.id} t={manager.Timer.Total:F1} s" +
                (teamRace != null ? $" ganador={teamRace.Winner} serie={TeamRaceSeries.Wins(0)}-{TeamRaceSeries.Wins(1)}" : ""));
        }

        private static bool PrepareCrew()
        {
            var catalog = GameCatalog.Instance;
            var session = Services.Session;
            var difficulty = catalog.FindDifficulty("Normal");
            if (difficulty == null || catalog.characters.Length < 4 || catalog.characters.Take(4).Any(character => character == null))
                return false;
            session.ClearPlayers();
            session.Difficulty = difficulty;
            for (int i = 0; i < 4; i++)
                session.AddPlayer(new PlayerSlot(i, catalog.playerPalette.Get(i), null, null) { IsBot = true, Character = catalog.characters[i] });
            return true;
        }

        private static bool FourBots(System.Collections.Generic.IReadOnlyList<PlayerSlot> slots) =>
            slots.Count == 4 && slots.All(slot => slot.IsBot);

        private static DateTime FindDailyDate()
        {
            var start = new DateTime(2026, 11, 24);
            var modifiers = ModesConfig.Instance.modifiers;
            for (int i = 0; i < 31; i++)
            {
                var date = start.AddDays(i);
                var modifier = DailyChallenge.ModifierFor(DailyChallenge.SeedFor(date), modifiers);
                if (modifier != null && modifier.kind != ModifierKind.ReversedFarts &&
                    modifier.kind != ModifierKind.LunarGravity && modifier.kind != ModifierKind.SingleChamber)
                    return date;
            }
            return start;
        }

        private static void DamageChambers(RaftChambers chambers)
        {
            for (int i = 0; i < RaftChambers.CHAMBER_COUNT; i++)
            {
                if (chambers.HasShield && chambers.IsIntact(i))
                    chambers.PopChamber(i);
                chambers.PopChamber(i);
            }
        }

        private static IEnumerator WaitFor(Func<bool> condition, float timeout)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < until)
                yield return null;
        }

        private void CountErrors(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert ||
                (type == LogType.Warning && message.StartsWith("No se pudo guardar")))
                errors++;
        }
    }
}
