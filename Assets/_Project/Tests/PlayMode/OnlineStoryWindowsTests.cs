#if UNITY_EDITOR_WIN
using System.Collections;
using System.Diagnostics;
using System.IO;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Online;
using GasSafari.Save;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public sealed class OnlineStoryWindowsTests
    {
        internal const string DevelopmentBuildDirectory = "Builds/PV-78-Perf";

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(520000)]
        public IEnumerator EditorAndBuildFinishW1_1ThroughRelay() => Run(relayOnly: false);

        [UnityTest, Explicit("Diagnostic when Unity Lobby is unavailable."), Timeout(520000)]
        public IEnumerator EditorAndBuildFinishW1_1ThroughDirectRelay() => Run(relayOnly: true);

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(520000)]
        public IEnumerator EditorAndCurrentBuildFinishW1_1ThroughLobby() => Run(false);

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(170000)]
        public IEnumerator EditorAndCurrentBuildJoinLobbyAndRunW1_1() => Run(false, smokeOnly: true);

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(200000)]
        public IEnumerator MeasureRaftPresentationInW1_1() => Run(false, measureRaft: true);

        [UnityTest, Explicit("Requires the PV-85 development player and Unity Relay."), Timeout(170000)]
        public IEnumerator IntroAndCheckpointCrocodilesReachRelayGuest() => Run(true, checkpointCrocodiles: true);

        private static IEnumerator Run(bool relayOnly, bool smokeOnly = false, bool measureRaft = false,
            bool checkpointCrocodiles = false)
        {
            var root = Path.GetFullPath(checkpointCrocodiles ? "Builds/GasSafari_v1.1/OnlineQA" : DevelopmentBuildDirectory);
            var exe = Path.Combine(root, "GasSafari.exe");
            Assert.IsTrue(File.Exists(exe), exe);
            var folder = Path.Combine(root, "trial-" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            float deadline = Time.realtimeSinceStartup + (smokeOnly || measureRaft || checkpointCrocodiles ? 150f : OnlineStoryProbe.Timeout);
            Process guest = null;
            NetSession session = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("01_Titulo");
                yield return OnlineStoryProbe.WaitUntil(() => Services.IsReady && MenuApp.Current?.Top != null, deadline);
                Services.Progression.Initialize(new SaveSystem(Path.Combine(folder, "host-save.json")));
                OnlineStoryProbe.ShowRoom();
                session = NetSession.GetOrCreate();
                if (measureRaft)
                    OnlineReconnectProbe.SetDelay(session, 75);
                yield return OnlineStoryProbe.WaitUntil(() => !session.IsBusy,
                    Mathf.Min(deadline, Time.realtimeSinceStartup + 15f));
                if (session.RoomCode != null)
                {
                    var leavePreviousRoom = session.LeaveAsync();
                    yield return OnlineStoryProbe.WaitUntil(() => leavePreviousRoom.IsCompleted, deadline);
                }
                Assert.That(session.RoomCode, Is.Null, "La sala del ensayo previo debe cerrarse.");
                var create = OnlineStoryProbe.OpenTestRoom(session, relayOnly);
                yield return OnlineStoryProbe.WaitUntil(() => create.IsCompleted, deadline);
                Assert.That(session.RoomCode, Is.Not.Null.And.Not.Empty, session.StatusKey);
                if (checkpointCrocodiles)
                    session.Match.SelectCharacter(5);
                else
                    OnlineStoryProbe.Click("ChooseCharacter");

                string outcome = Path.Combine(folder, "guest.outcome");
                string guestStage = Path.Combine(folder, "guest.stage");
                string relayOption = relayOnly ? OnlineStoryProbe.RelayOnlyArgument : string.Empty;
                string measurementOption = measureRaft ? OnlineStoryProbe.RaftMeasurementArgument : string.Empty;
                string checkpointOption = checkpointCrocodiles ? "-batchmode " + OnlineStoryProbe.CheckpointCrocodilesArgument : string.Empty;
                guest = Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    Arguments = $"{relayOption} {measurementOption} {checkpointOption} -gasSafariProfile m804-trial {OnlineStoryProbe.GuestArgument} {session.RoomCode} \"{folder}\" " +
                        $"-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "guest.log")}\""
                });
                bool GuestIsReady() => File.Exists(guestStage) && (checkpointCrocodiles
                    ? session.Match.Roster.CharacterAt(1) != 0 && session.Match.CanStart
                    : GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true &&
                        (relayOnly || session.PlayerCount == 2));
                yield return OnlineStoryProbe.WaitUntil(() => GuestIsReady() || File.Exists(outcome) || guest.HasExited,
                    Mathf.Min(deadline, Time.realtimeSinceStartup + 60f));
                Assert.IsTrue(GuestIsReady(), File.Exists(outcome) ? File.ReadAllText(outcome) :
                    (guest.HasExited ? $"El invitado salió con código {guest.ExitCode}." : "La sala sigue esperando al invitado."));
                if (checkpointCrocodiles)
                {
                    Assert.IsTrue(session.Match.CanStart, session.StatusKey);
                    Assert.AreEqual("W1-1", session.Match.Levels[session.Match.LevelIndex].id);
                    session.Match.StartLevel();
                    Assert.IsFalse(session.Match.IsInRoom, session.StatusKey);
                    yield return CheckCheckpointCrocodiles(session, folder, outcome, deadline);
                    yield break;
                }
                OnlineStoryProbe.Click("Start");
                yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null && LevelManager.Current.State == LevelState.Running,
                    Mathf.Min(deadline, Time.realtimeSinceStartup + 45f));
                var level = LevelManager.Current;
                Assert.IsNotNull(level, session.StatusKey);
                Assert.AreEqual("W1-1", level.Data.id);
                Assert.AreEqual(4, level.Avatars.Count);
                for (int i = 0; i < level.Avatars.Count; i++)
                    Assert.IsNotNull(level.Avatars[i], "Cupo " + i);

                var trial = new ExecutionLevel(level, folder, "host");
                float inputDeadline = Mathf.Min(deadline, Time.realtimeSinceStartup + 12f);
                yield return OnlineStoryProbe.WaitUntil(() => trial.ReceivedGuestCue, inputDeadline);
                File.WriteAllText(Path.Combine(folder, "guest-command.txt"), trial.ReceivedGuestCue.ToString());
                if (measureRaft)
                {
                    Assert.IsTrue(trial.ReceivedGuestCue, "El comando del invitado no llegó por la sala de Lobby.");
                    OnlineStoryProbe.Autopilot(trial);
                    yield return trial.Observe(Mathf.Min(deadline, Time.realtimeSinceStartup + 64f), measureRaft: true);
                    NetworkRaftWindowsTests.MeasureStory(folder);
                    yield break;
                }
                if (smokeOnly)
                {
                    Assert.IsTrue(trial.ReceivedGuestCue, "El comando del invitado no llegó por la sala de Lobby.");
                    yield return trial.Observe(Mathf.Min(deadline, Time.realtimeSinceStartup + 32f));
                    yield break;
                }
                OnlineStoryProbe.Autopilot(trial);
                yield return trial.Observe(deadline);
                Assert.IsNotNull(trial.Results, "W1-1 no llegó a resultados.");
                Assert.IsNotNull(Services.Progression.Data.FindLevel("W1-1"));
                string signature = trial.ResultSignature;
                OnlineStoryProbe.Click("Next");
                yield return OnlineStoryProbe.WaitUntil(() => File.Exists(outcome), deadline);
                Assert.IsTrue(File.Exists(outcome), "Sin confirmación del invitado.");
                Assert.AreEqual("results=" + signature + ";saved=False;returned=True", File.ReadAllText(outcome));
                Assert.IsInstanceOf<OnlineRoomScreen>(MenuApp.Current.Top);
                Assert.IsTrue(trial.ReceivedGuestCue, "El pedo del invitado no llegó al anfitrión.");
            }
            finally
            {
                if (session != null)
                    _ = session.LeaveAsync();
                if (guest != null)
                {
                    if (!guest.HasExited)
                        guest.CloseMainWindow();
                    guest.Dispose();
                }
            }
        }

        private static IEnumerator CheckCheckpointCrocodiles(NetSession session, string folder, string outcome, float deadline)
        {
            string guestIntro = Path.Combine(folder, "guest.intro");
            yield return OnlineStoryProbe.WaitUntil(() => Object.FindFirstObjectByType<StoryPlayer>() != null,
                Mathf.Min(deadline, Time.realtimeSinceStartup + 45f));
            var intro = Object.FindFirstObjectByType<StoryPlayer>();
            var level = LevelManager.Current;
            Assert.IsNotNull(intro, $"Estado de sala: {session.StatusKey}, en sala={session.Match.IsInRoom}, " +
                $"escena={SceneManager.GetActiveScene().name}, nivel={level?.Data?.id}, estado={level?.State}, inició={level?.HasBegun}");
            float introStarted = Time.realtimeSinceStartup;
            intro.Skip();
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(LevelState.Intro, level.State, "el anfitrión espera a quien sigue viendo la viñeta");
            yield return OnlineStoryProbe.WaitUntil(() => level.State != LevelState.Intro, Mathf.Min(deadline, introStarted + 21f));
            Assert.AreEqual(LevelState.Countdown, level.State, "la espera de la intro tiene un máximo de 20 s");
            Assert.IsTrue(File.Exists(guestIntro), "el invitado vio la historia");
            yield return OnlineStoryProbe.WaitUntil(() => level.State == LevelState.Running, deadline);
            Assert.AreEqual(LevelState.Running, level.State);
            StoryCheckpointTests.ReachFirstCheckpoint(level);
            Assert.AreEqual(2, level.Crocodiles.VisibleCount);
            yield return OnlineStoryProbe.WaitUntil(() => File.Exists(outcome), Mathf.Min(deadline, Time.realtimeSinceStartup + 12f));
            Assert.IsTrue(File.Exists(outcome), "el invitado recibió la aparición");
            Assert.AreEqual("crocodiles=2", File.ReadAllText(outcome));
        }
    }
}
#endif
