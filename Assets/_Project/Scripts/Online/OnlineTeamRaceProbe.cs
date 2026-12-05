#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Modes;
using GasSafari.Progression;
using GasSafari.VFX;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GasSafari.Online
{
    // Ensayo de Carrera por Equipos online (M8-06) entre el editor (anfitrión) y un Development Build (invitado):
    // la misma pista en las 3 carreras, el anfitrión en Azul y el invitado en Naranja. Escribe en la carpeta del ensayo
    // team.stage (avance del invitado) y team.outcome (resumen final), con los errores de consola del invitado.
    public static class OnlineTeamRaceProbe
    {
        public const string Argument = "-gasSafariTeamTrial";
        public const string StageFile = "team.stage";
        public const string OutcomeFile = "team.outcome";
        private static int errors;
        private static string firstError;

        public static bool Requested => Array.IndexOf(Environment.GetCommandLineArgs(), Argument) >= 0;

        // Anfitrión: elige Equipos y fija las 3 pistas para el ensayo.
        public static bool PrepareHostRoom(NetSession session, string trackId)
        {
            var match = session.Match;
            if (match == null || !match.IsHost)
                return false;
            match.SelectMode(OnlineMatch.ModeTeamRace);
            var track = GameCatalog.Instance.FindLevel(trackId);
            return track != null && match.SetTrialTracks(new[] { track, track, track });
        }

        public static TeamRaceMode Mode => GameModeBase.Current as TeamRaceMode;

        public static bool RaceRunning(int raceIndex)
        {
            var mode = Mode;
            var level = LevelManager.Current;
            return mode != null && mode.IsOnline && mode.IsReady && level != null && mode.Level == level &&
                level.State == LevelState.Running && TeamRaceSeries.RaceIndex == raceIndex &&
                mode.Rafts[TeamRaceMode.BLUE] != null && mode.Rafts[TeamRaceMode.ORANGE] != null;
        }

        public static bool ResultsShown
        {
            get
            {
                var mode = Mode;
                return mode != null && mode.Winner >= 0 && mode.Level.State == LevelState.Results &&
                    mode.Hud != null && mode.Hud.ResultsPanel != null && mode.Hud.ResultsPanel.activeSelf;
            }
        }

        // Ganador, tiempo y marcador de la carrera, iguales en las dos instancias.
        public static string ResultSignature => string.Format(CultureInfo.InvariantCulture, "winner={0};time={1:F2};score={2}-{3};race={4}",
            Mode.Winner, Mode.WinnerTime, TeamRaceSeries.Wins(0), TeamRaceSeries.Wins(1), TeamRaceSeries.RaceIndex);

        // Equipo propio, cámara y tripulaciones vistas por esta instancia.
        public static string Describe()
        {
            var mode = Mode;
            var match = NetSession.CurrentMatch;
            int seat = match != null ? match.LocalSeat : -1;
            var rig = UnityEngine.Object.FindFirstObjectByType<RaftCameraRig>();
            int cameraTeam = rig != null ? mode.TeamOf(rig.Raft) : -1;
            var crews = UnityEngine.Object.FindObjectsByType<NetworkCrew>(FindObjectsSortMode.None);
            int avatars = 0;
            bool ownAvatar = false;
            foreach (var crew in crews)
            {
                for (int i = 0; i < GameSession.MAX_PLAYERS; i++)
                {
                    if (crew.GetAvatar(i) == null)
                        continue;
                    avatars++;
                    ownAvatar |= i == seat && mode.TeamOf(crew.GetComponent<Raft.RaftController>()) == TeamRaceSeries.TeamOf(seat);
                }
            }
            return string.Format(CultureInfo.InvariantCulture, "seat={0};team={1};view={2};camera={3};crews={4};avatars={5};own={6};track={7}",
                seat, TeamRaceSeries.TeamOf(seat), mode.ViewTeam, cameraTeam, crews.Length, avatars, ownAvatar,
                mode.Level.Data != null ? mode.Level.Data.id : "?");
        }

        // Anfitrión: bots en los 4 animales de las dos balsas para terminar la pista.
        public static void Autopilot()
        {
            foreach (var crew in UnityEngine.Object.FindObjectsByType<NetworkCrew>(FindObjectsSortMode.None))
            {
                for (int seat = 0; seat < GameSession.MAX_PLAYERS; seat++)
                {
                    var avatar = crew.GetAvatar(seat);
                    if (avatar != null)
                        RaftSpawner.AttachBot(avatar, new PlayerSlot(seat, avatar.PlayerColor, null, null)
                            { IsBot = true, Character = avatar.Character });
                }
            }
        }

        // Anfitrión: cuenta los pedos que llegan del cupo del invitado, en cualquiera de las dos balsas.
        public static Func<int> CountCues(int seat)
        {
            int count = 0;
            foreach (var crew in UnityEngine.Object.FindObjectsByType<NetworkCrew>(FindObjectsSortMode.None))
                crew.CuePlayed += (slot, cue) =>
                {
                    if (slot == seat && cue == AvatarCue.Puff)
                        count++;
                };
            return () => count;
        }

        public static void PressNext()
        {
            var hud = Mode?.Hud;
            if (hud != null && hud.NextButton != null && hud.NextButton.interactable)
                hud.NextButton.onClick.Invoke();
        }

        public static void TrackErrors()
        {
            errors = 0;
            firstError = null;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
                return;
            errors++;
            firstError ??= message;
        }

        // Invitado: carrera 1 completa, resultados compartidos y carga de la carrera 2.
        public static IEnumerator WatchGuest(NetSession session, string folder, float deadline)
        {
            TrackErrors();
            string stage = Path.Combine(folder, StageFile);
            string outcome = Path.Combine(folder, OutcomeFile);
            var log = new List<string>();
            void Stage(string line)
            {
                log.Add(line);
                File.WriteAllText(stage, string.Join("\n", log));
            }

            Stage("waiting race 0");
            yield return OnlineStoryProbe.WaitUntil(() => RaceRunning(0), deadline);
            if (!RaceRunning(0))
            {
                Finish(outcome, "race 0 never started: " + session.StatusKey);
                yield break;
            }
            Stage("race0 " + Describe());
            yield return Taps(deadline);
            Stage("taps sent");

            yield return OnlineStoryProbe.WaitUntil(() => ResultsShown, deadline);
            if (!ResultsShown)
            {
                Finish(outcome, "race 0 results missing");
                yield break;
            }
            var hud = Mode.Hud;
            string race0 = ResultSignature + ";next=" + (hud.NextButton.gameObject.activeSelf && !hud.NextButton.interactable ? "wait" : "?") +
                ";headline=" + hud.Headline;
            Stage("results " + race0);

            yield return OnlineStoryProbe.WaitUntil(() => RaceRunning(1), deadline);
            if (!RaceRunning(1))
            {
                Finish(outcome, "race 1 never started; " + race0);
                yield break;
            }
            string race1 = Describe();
            Stage("race1 " + race1);
            File.WriteAllText(outcome, "ok;" + race0 + ";race1=" + race1 + ";errors=" + errors + (firstError != null ? ";first=" + firstError : ""));
            yield return OnlineStoryProbe.WaitUntil(() => false, Mathf.Min(deadline, Time.realtimeSinceStartup + 5f));
            yield return session.LeaveAsync();
            Application.Quit(errors == 0 ? 0 : 1);
        }

        private static IEnumerator Taps(float deadline)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            for (int attempt = 0; attempt < 4 && Time.realtimeSinceStartup < deadline; attempt++)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                for (int frame = 0; frame < 3; frame++)
                    yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                float release = Time.realtimeSinceStartup + 1f;
                while (Time.realtimeSinceStartup < release)
                    yield return null;
            }
        }

        private static void Finish(string path, string error)
        {
            File.WriteAllText(path, error + ";errors=" + errors + (firstError != null ? ";first=" + firstError : ""));
            Application.Quit(1);
        }
    }
}
#endif
