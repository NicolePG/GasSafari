#if UNITY_EDITOR_WIN
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using GasSafari.Bots;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Modes;
using GasSafari.Online;
using GasSafari.Save;
using GasSafari.UI;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // M8-06: Carrera por Equipos online entre el editor (anfitrión, Azul) y el Development Build (invitado, Naranja) por
    // Lobby y Relay. W1-3 completa de la salida a la meta, resultados de la serie iguales en las dos instancias y carga
    // de la carrera 2 sin volver a la sala.
    public sealed class OnlineTeamRaceWindowsTests
    {
        internal const string DevelopmentBuildDirectory = "Builds/PV-73-Team";
        private const float Budget = 600f;
        private Process guest;
        private NetSession session;
        private HashSet<AudioListener> originalListeners;
        private HashSet<EventSystem> originalEventSystems;

        [SetUp]
        public void RememberSceneComponents()
        {
            originalListeners = new HashSet<AudioListener>(FindAll<AudioListener>());
            originalEventSystems = new HashSet<EventSystem>(FindAll<EventSystem>());
        }

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(660000)]
        public IEnumerator EditorAndBuildRaceW1_3InTeams()
        {
            var root = Path.GetFullPath(DevelopmentBuildDirectory);
            var exe = Path.Combine(root, "GasSafari.exe");
            Assert.IsTrue(File.Exists(exe), exe);
            var folder = Path.Combine(root, "team-" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            float deadline = Time.realtimeSinceStartup + Budget;
            yield return SceneManager.LoadSceneAsync("01_Titulo");
            yield return OnlineStoryProbe.WaitUntil(() => Services.IsReady && MenuApp.Current?.Top != null, deadline);
            Services.Progression.Initialize(new SaveSystem(Path.Combine(folder, "host-save.json")));
            OnlineStoryProbe.ShowRoom();
            session = NetSession.GetOrCreate();
            yield return OnlineStoryProbe.WaitUntil(() => !session.IsBusy, Mathf.Min(deadline, Time.realtimeSinceStartup + 15f));
            if (session.RoomCode != null)
            {
                var leavePrevious = session.LeaveAsync();
                yield return OnlineStoryProbe.WaitUntil(() => leavePrevious.IsCompleted, deadline);
            }
            var create = session.CreateAsync();
            yield return OnlineStoryProbe.WaitUntil(() => create.IsCompleted, deadline);
            Assert.That(session.RoomCode, Is.Not.Null.And.Not.Empty, session.StatusKey);
            Assert.IsTrue(OnlineTeamRaceProbe.PrepareHostRoom(session, "W1-3"), "No se pudo elegir Equipos con W1-3.");
            OnlineStoryProbe.Click("ChooseCharacter");

            string outcome = Path.Combine(folder, OnlineTeamRaceProbe.OutcomeFile);
            string guestStage = Path.Combine(folder, "guest.stage");
            string guestFinal = Path.Combine(folder, "guest.outcome");
            guest = Process.Start(new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                Arguments = $"{OnlineTeamRaceProbe.Argument} -gasSafariProfile m806-trial {OnlineStoryProbe.GuestArgument} {session.RoomCode} \"{folder}\" " +
                    $"-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "guest.log")}\""
            });
            bool GuestIsReady() => Read(guestStage).StartsWith("character") &&
                GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true && session.PlayerCount == 2;
            yield return OnlineStoryProbe.WaitUntil(() => GuestIsReady() || File.Exists(guestFinal) || guest.HasExited,
                Mathf.Min(deadline, Time.realtimeSinceStartup + 90f));
            Assert.IsTrue(GuestIsReady(), File.Exists(guestFinal) ? Read(guestFinal) :
                guest.HasExited ? $"El invitado salió con código {guest.ExitCode}." : "La sala sigue esperando al invitado.");
            Assert.AreEqual(TeamRaceMode.ORANGE, TeamRaceSeries.TeamOf(1), "El invitado entra al equipo con menos jugadores.");

            OnlineStoryProbe.Click("Start");
            yield return OnlineStoryProbe.WaitUntil(() => OnlineTeamRaceProbe.RaceRunning(0), Mathf.Min(deadline, Time.realtimeSinceStartup + 60f));
            Assert.IsTrue(OnlineTeamRaceProbe.RaceRunning(0), "La carrera 1 no arrancó: " + session.StatusKey);
            string hostView = OnlineTeamRaceProbe.Describe();
            File.WriteAllText(Path.Combine(folder, "host-race0.txt"), hostView);
            StringAssert.Contains("team=0;view=0;camera=0;crews=2;avatars=4;own=True;track=W1-3", hostView);

            var cues = OnlineTeamRaceProbe.CountCues(1);
            yield return OnlineStoryProbe.WaitUntil(() => cues() > 0, Mathf.Min(deadline, Time.realtimeSinceStartup + 20f));
            Assert.Greater(cues(), 0, "El pedo del invitado no llegó a su balsa Naranja.");
            var guestRace0 = Read(Path.Combine(folder, OnlineTeamRaceProbe.StageFile));
            StringAssert.Contains("team=1;view=1;camera=1;crews=2;avatars=4;own=True;track=W1-3", guestRace0);

            OnlineTeamRaceProbe.Autopilot();
            yield return OnlineStoryProbe.WaitUntil(() => OnlineTeamRaceProbe.ResultsShown, deadline);
            Assert.IsTrue(OnlineTeamRaceProbe.ResultsShown, "W1-3 no llegó a la meta con resultados de la serie.");
            string signature = OnlineTeamRaceProbe.ResultSignature;
            File.WriteAllText(Path.Combine(folder, "host-results.txt"), signature);
            string stageFile = Path.Combine(folder, OnlineTeamRaceProbe.StageFile);
            yield return OnlineStoryProbe.WaitUntil(() => Read(stageFile).Contains("results "),
                Mathf.Min(deadline, Time.realtimeSinceStartup + 15f));
            StringAssert.Contains("results " + signature + ";next=wait", Read(stageFile));

            OnlineTeamRaceProbe.PressNext();
            yield return OnlineStoryProbe.WaitUntil(() => OnlineTeamRaceProbe.RaceRunning(1), Mathf.Min(deadline, Time.realtimeSinceStartup + 60f));
            Assert.IsTrue(OnlineTeamRaceProbe.RaceRunning(1), "La carrera 2 no arrancó.");
            yield return OnlineStoryProbe.WaitUntil(() => File.Exists(outcome), Mathf.Min(deadline, Time.realtimeSinceStartup + 30f));
            Assert.IsTrue(File.Exists(outcome), "Sin resumen del invitado.");
            string guestOutcome = Read(outcome);
            StringAssert.StartsWith("ok;" + signature, guestOutcome);
            StringAssert.EndsWith("errors=0", guestOutcome);
        }

        // M8-05 en la balsa Naranja: el invitado sale a mitad de W1-3, un bot toma su animal sin parar la carrera y, al
        // volver con el mismo código, recupera el mismo animal y su cámara vuelve a la balsa Naranja.
        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(300000)]
        public IEnumerator GuestReclaimsItsOrangeAvatarMidRace()
        {
            var root = Path.GetFullPath(DevelopmentBuildDirectory);
            var exe = Path.Combine(root, "GasSafari.exe");
            Assert.IsTrue(File.Exists(exe), exe);
            var folder = Path.Combine(root, "team-rejoin-" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            float deadline = Time.realtimeSinceStartup + 280f;
            yield return SceneManager.LoadSceneAsync("01_Titulo");
            yield return OnlineStoryProbe.WaitUntil(() => Services.IsReady && MenuApp.Current?.Top != null, deadline);
            Services.Progression.Initialize(new SaveSystem(Path.Combine(folder, "host-save.json")));
            OnlineStoryProbe.ShowRoom();
            session = NetSession.GetOrCreate();
            yield return OnlineStoryProbe.WaitUntil(() => !session.IsBusy, Mathf.Min(deadline, Time.realtimeSinceStartup + 15f));
            if (session.RoomCode != null)
            {
                var leavePrevious = session.LeaveAsync();
                yield return OnlineStoryProbe.WaitUntil(() => leavePrevious.IsCompleted, deadline);
            }
            var create = session.CreateAsync();
            yield return OnlineStoryProbe.WaitUntil(() => create.IsCompleted, deadline);
            Assert.That(session.RoomCode, Is.Not.Null.And.Not.Empty, session.StatusKey);
            Assert.IsTrue(OnlineTeamRaceProbe.PrepareHostRoom(session, "W1-3"));
            OnlineStoryProbe.Click("ChooseCharacter");
            string guestStage = Path.Combine(folder, "guest.stage");
            string profile = "m806-" + System.Guid.NewGuid().ToString("N").Substring(0, 16);
            guest = StartReconnectGuest(exe, session.RoomCode, folder, profile, false);
            bool GuestIsReady() => Read(guestStage).StartsWith("character") &&
                GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true && session.PlayerCount == 2;
            yield return OnlineStoryProbe.WaitUntil(() => GuestIsReady() || guest.HasExited, Mathf.Min(deadline, Time.realtimeSinceStartup + 90f));
            Assert.IsTrue(GuestIsReady(), guest.HasExited ? $"El invitado salió con código {guest.ExitCode}." :
                $"Sala sin invitado: etapa '{Read(guestStage)}', jugadores {session.PlayerCount}, " +
                $"Start {GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable}, " +
                $"invitado '{GameObject.Find("Player1")?.GetComponent<LocalizedText>()?.Label?.text}'.");
            OnlineStoryProbe.Click("Start");
            yield return OnlineStoryProbe.WaitUntil(() => OnlineTeamRaceProbe.RaceRunning(0), Mathf.Min(deadline, Time.realtimeSinceStartup + 60f));
            Assert.IsTrue(OnlineTeamRaceProbe.RaceRunning(0), "La carrera no arrancó.");

            var mode = OnlineTeamRaceProbe.Mode;
            var orange = mode.Rafts[TeamRaceMode.ORANGE].GetComponent<NetworkCrew>();
            var avatar = orange.GetAvatar(1);
            Assert.IsNotNull(avatar, "El cupo del invitado va en la balsa Naranja.");
            int puffs = 0;
            avatar.GetComponent<FartThruster>().Farted += (type, impulse, strength) =>
            {
                if (type == FartType.Puff && (!avatar.TryGetComponent<BotBrain>(out var bot) || !bot.enabled))
                    puffs++;
            };
            string initialFile = Path.Combine(folder, "W1-3.initial");
            yield return OnlineStoryProbe.WaitUntil(() => puffs > 0 && Read(initialFile).Length > 0, Mathf.Min(deadline, Time.realtimeSinceStartup + 20f));
            Assert.Greater(puffs, 0, "Comando del invitado antes de salir.");
            string initial = Read(initialFile);

            guest.Refresh();
            Assert.IsTrue(guest.CloseMainWindow(), "No se pudo cerrar la ventana del invitado.");
            yield return OnlineStoryProbe.WaitUntil(() => guest.HasExited &&
                avatar.TryGetComponent<BotBrain>(out var bot) && bot.enabled, Mathf.Min(deadline, Time.realtimeSinceStartup + 35f));
            Assert.IsTrue(guest.HasExited, "El ejecutable del invitado siguió abierto.");
            guest.Dispose();
            guest = null;
            Assert.IsTrue(avatar.TryGetComponent<BotBrain>(out var replacement) && replacement.enabled, "Un bot toma el animal Naranja.");
            Assert.AreSame(avatar, orange.GetAvatar(1));
            var level = mode.Level;
            float takeover = level.Timer.Total;
            yield return new WaitForSecondsRealtime(5f);
            Assert.Greater(level.Timer.Total, takeover);
            Assert.AreEqual(LevelState.Running, level.State);

            int before = puffs;
            guest = StartReconnectGuest(exe, session.RoomCode, folder, profile, true);
            string resumedFile = Path.Combine(folder, "W1-3.resumed");
            string teamView = Path.Combine(folder, "reconnect.team");
            yield return OnlineStoryProbe.WaitUntil(() => guest.HasExited ||
                (puffs > before && Read(resumedFile).Length > 0 && Read(teamView).Length > 0),
                Mathf.Min(deadline, Time.realtimeSinceStartup + 80f));
            Assert.Greater(puffs, before, Read(Path.Combine(folder, "guest.outcome")));
            Assert.AreSame(avatar, orange.GetAvatar(1));
            Assert.IsFalse(replacement.enabled);
            Assert.AreEqual(initial, Read(resumedFile));
            StringAssert.Contains("|True", initial, "La balsa Naranja es cinemática en el invitado.");
            StringAssert.Contains("team=1;view=1;camera=1;crews=2;avatars=4;own=True;track=W1-3", Read(teamView));
            TestContext.WriteLine($"Reentrada en la balsa Naranja con el mismo animal: {initial}. Reloj: {takeover:F2} → {level.Timer.Total:F2} s.");

            var closing = session.LeaveAsync();
            yield return OnlineStoryProbe.WaitUntil(() => closing.IsCompleted, deadline);
            string notice = Path.Combine(folder, "reconnect.host-loss");
            yield return OnlineStoryProbe.WaitUntil(() => File.Exists(notice) || guest.HasExited, Mathf.Min(deadline, Time.realtimeSinceStartup + 35f));
            Assert.AreEqual("True", Read(notice));
            Assert.IsEmpty(Read(Path.Combine(folder, "guest.errors")));
        }

        private static Process StartReconnectGuest(string exe, string code, string folder, string profile, bool relaunch)
        {
            string restart = relaunch ? OnlineReconnectProbe.RelaunchArgument : string.Empty;
            string log = Path.Combine(folder, relaunch ? "guest-relaunch.log" : "guest.log");
            return Process.Start(new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                Arguments = $"-gasSafariProfile {profile} {OnlineStoryProbe.ReconnectArgument} {restart} " +
                    $"{OnlineStoryProbe.GuestArgument} {code} \"{folder}\" -screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{log}\""
            });
        }

        [UnityTearDown]
        public IEnumerator CloseRoomAndUnloadScenes()
        {
            if (guest != null)
            {
                if (!guest.HasExited)
                {
                    guest.Refresh();
                    guest.CloseMainWindow();
                    yield return OnlineStoryProbe.WaitUntil(() => guest.HasExited, Time.realtimeSinceStartup + 10f);
                    if (!guest.HasExited)
                        guest.Kill();
                }
                guest.Dispose();
                guest = null;
            }

            if (session != null)
            {
                yield return OnlineStoryProbe.WaitUntil(() => !session.IsBusy, Time.realtimeSinceStartup + 25f);
                var leaving = session.LeaveAsync();
                yield return OnlineStoryProbe.WaitUntil(() => leaving.IsCompleted, Time.realtimeSinceStartup + 25f);

                var manager = session.GetComponent<NetworkManager>();
                if (manager != null && manager.IsListening && !manager.ShutdownInProgress)
                    manager.Shutdown();
                yield return OnlineStoryProbe.WaitUntil(() => manager == null || !manager.ShutdownInProgress,
                    Time.realtimeSinceStartup + 10f);
                Object.Destroy(session.gameObject);
                session = null;
            }

            yield return OnlineStoryProbe.WaitUntil(() => !SceneLoader.IsLoading, Time.realtimeSinceStartup + 10f);
            SceneLoader.Dispose();
            var empty = SceneManager.CreateScene("OnlineTeamRaceTestCleanup");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(scene);
            }
            DestroyNewPersistentComponents(originalListeners);
            DestroyNewPersistentComponents(originalEventSystems);
            if (Services.IsReady)
            {
                Services.Session.ClearPlayers();
                Services.Session.RunMode = GasSafari.Progression.ProgressionRules.MODE_STORY;
                Services.Session.IsOnline = false;
            }
            TeamRaceSeries.Reset();
            yield return null;
        }

        private static T[] FindAll<T>() where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static void DestroyNewPersistentComponents<T>(HashSet<T> originals) where T : Component
        {
            foreach (var component in FindAll<T>())
                if (!originals.Contains(component))
                    Object.Destroy(component);
        }

        // El invitado escribe estos archivos mientras corre: leer sin bloquear su escritura.
        private static string Read(string path)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (IOException)
            {
                return string.Empty;
            }
        }
    }
}
#endif
