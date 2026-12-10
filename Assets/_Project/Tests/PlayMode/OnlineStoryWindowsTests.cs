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

        // PV-86: anfitrión en el editor e invitado en el build de desarrollo, por Relay: el pulpo en W1-1 y el dragón en W1-4.
        [UnityTest, Explicit("Requires the PV-86 development player and Unity Relay."), Timeout(480000)]
        public IEnumerator StoryBossReachesRelayGuest([Values("W1-1", "W1-4")] string id) => Run(true, storyBoss: id);

        // PV-86 TAREA 4: el anfitrión (editor) deja a todos al agua sin reaparición; el invitado (build) ve «¡Perdiste!» y
        // los dos vuelven al menú, el invitado sin aviso de error.
        [UnityTest, Explicit("Requires the PV-86 development player and Unity Relay."), Timeout(300000)]
        public IEnumerator DefeatReachesRelayGuest() => Run(true, defeat: true);

        private static IEnumerator Run(bool relayOnly, bool smokeOnly = false, bool measureRaft = false,
            bool checkpointCrocodiles = false, string storyBoss = null, bool defeat = false)
        {
            // PV-86: al cerrar la sala NGO escribe errores de transporte ("Failed to send Ping message to host");
            // no son fallos de la prueba, que revisa el resultado del anfitrión y el informe del invitado.
            LogAssert.ignoreFailingMessages = true;
            bool roomTrial = checkpointCrocodiles || storyBoss != null || defeat;
            var root = Path.GetFullPath(roomTrial ? "Builds/GasSafari_v1.1/OnlineQA" : DevelopmentBuildDirectory);
            var exe = Path.Combine(root, "GasSafari.exe");
            Assert.IsTrue(File.Exists(exe), exe);
            var folder = Path.Combine(root, "trial-" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            float deadline = Time.realtimeSinceStartup + (storyBoss != null ? 440f : defeat ? 240f :
                smokeOnly || measureRaft || checkpointCrocodiles ? 150f : OnlineStoryProbe.Timeout);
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
                if (roomTrial)
                    session.Match.SelectCharacter(5);
                else
                    OnlineStoryProbe.Click("ChooseCharacter");

                string outcome = Path.Combine(folder, "guest.outcome");
                string guestStage = Path.Combine(folder, "guest.stage");
                string relayOption = relayOnly ? OnlineStoryProbe.RelayOnlyArgument : string.Empty;
                string measurementOption = measureRaft ? OnlineStoryProbe.RaftMeasurementArgument : string.Empty;
                string checkpointOption = checkpointCrocodiles ? "-batchmode " + OnlineStoryProbe.CheckpointCrocodilesArgument
                    : storyBoss != null ? OnlineStoryBossProbe.Argument
                    : defeat ? OnlineStoryBossProbe.DefeatArgument : string.Empty;
                guest = Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    Arguments = $"{relayOption} {measurementOption} {checkpointOption} -gasSafariProfile m804-trial {OnlineStoryProbe.GuestArgument} {session.RoomCode} \"{folder}\" " +
                        $"-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "guest.log")}\""
                });
                bool GuestIsReady() => File.Exists(guestStage) && (roomTrial
                    ? session.Match.Roster.CharacterAt(1) != 0 && session.Match.CanStart
                    : GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true &&
                        (relayOnly || session.PlayerCount == 2));
                yield return OnlineStoryProbe.WaitUntil(() => GuestIsReady() || File.Exists(outcome) || guest.HasExited,
                    Mathf.Min(deadline, Time.realtimeSinceStartup + 60f));
                Assert.IsTrue(GuestIsReady(), File.Exists(outcome) ? File.ReadAllText(outcome) :
                    (guest.HasExited ? $"El invitado salió con código {guest.ExitCode}." : "La sala sigue esperando al invitado."));
                if (defeat)
                {
                    Assert.IsTrue(session.Match.CanStart, session.StatusKey);
                    for (int i = 0; i < session.Match.Levels.Count; i++)
                        if (session.Match.Levels[i].id == "W1-1")
                            session.Match.SelectLevel(i);
                    yield return null;
                    session.Match.StartLevel();
                    Assert.IsFalse(session.Match.IsInRoom, session.StatusKey);
                    yield return CheckDefeat(folder, outcome, deadline);
                    yield break;
                }
                if (storyBoss != null)
                {
                    Assert.IsTrue(session.Match.CanStart, session.StatusKey);
                    int index = -1;
                    for (int i = 0; i < session.Match.Levels.Count; i++)
                        if (session.Match.Levels[i].id == storyBoss)
                            index = i;
                    Assert.GreaterOrEqual(index, 0, storyBoss);
                    session.Match.SelectLevel(index);
                    yield return null;
                    session.Match.StartLevel();
                    Assert.IsFalse(session.Match.IsInRoom, session.StatusKey);
                    yield return CheckStoryBoss(storyBoss, folder, outcome, deadline);
                    yield break;
                }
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

        private static IEnumerator CheckDefeat(string folder, string outcome, float deadline)
        {
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null &&
                (LevelManager.Current.State == LevelState.Running || Object.FindFirstObjectByType<StoryPlayer>() != null),
                Mathf.Min(deadline, Time.realtimeSinceStartup + 45f));
            var intro = Object.FindFirstObjectByType<StoryPlayer>();
            if (intro != null && intro.IsPlaying)
                intro.Skip();
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null && LevelManager.Current.State == LevelState.Running,
                Mathf.Min(deadline, Time.realtimeSinceStartup + 40f));
            var level = LevelManager.Current;
            Assert.AreEqual(LevelState.Running, level.State);
            Assert.IsNotNull(level.Defeat, "el anfitrión vigila la derrota");
            yield return new WaitForSeconds(1f);
            // Como DefeatTests: todos al agua, lejos de la balsa y sin reaparición (el invitado incluido: lo simula el anfitrión).
            foreach (var avatar in level.Avatars)
                if (avatar.GetComponent<Bots.BotBrain>() is Bots.BotBrain brain)
                    brain.enabled = false;
            for (int tries = 0; tries < 60; tries++)
            {
                bool all = true;
                foreach (var avatar in level.Avatars)
                {
                    var fall = avatar.GetComponent<GasSafari.Characters.AvatarFall>();
                    if (!fall.IsOverboard)
                    {
                        all = false;
                        fall.Fall(Vector3.up * 2f + avatar.transform.right * 2f);
                    }
                }
                if (all)
                    break;
                yield return null;
            }
            var raftCenter = level.Raft.Body.position;
            foreach (var avatar in level.Avatars)
            {
                var fall = avatar.GetComponent<GasSafari.Characters.AvatarFall>();
                Assert.IsTrue(fall.IsOverboard, avatar.name + " al agua");
                fall.enabled = false;
                var away = avatar.transform.position - raftCenter;
                away.y = 0f;
                var body = avatar.GetComponent<Rigidbody>();
                body.isKinematic = true;
                body.position = raftCenter + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right) * 9f + Vector3.down * 3f;
                var swim = avatar.GetComponent<GasSafari.Characters.AvatarSwim>();
                if (swim != null)
                    swim.enabled = false;
            }
            float start = Time.realtimeSinceStartup;
            yield return OnlineStoryProbe.WaitUntil(() => level.Defeat.IsDefeated, Mathf.Min(deadline, Time.realtimeSinceStartup + 15f));
            Assert.IsTrue(level.Defeat.IsDefeated, "el anfitrión declara la derrota");
            UnityEngine.Debug.Log($"PV86ONLINE derrota del anfitrión a los {Time.realtimeSinceStartup - start:F1} s");
            yield return OnlineStoryProbe.WaitUntil(() => File.Exists(outcome), Mathf.Min(deadline, Time.realtimeSinceStartup + 45f));
            Assert.IsTrue(File.Exists(outcome), "sin informe del invitado: " +
                (File.Exists(Path.Combine(folder, "guest.stage")) ? File.ReadAllText(Path.Combine(folder, "guest.stage")) : "sin etapa"));
            string guest = File.ReadAllText(outcome);
            UnityEngine.Debug.Log("PV86ONLINE invitado derrota " + guest);
            StringAssert.Contains("showing=True", guest);
            StringAssert.Contains("visible=True", guest);
            StringAssert.Contains("title=True", guest);
            StringAssert.Contains("button=True", guest);
            StringAssert.Contains("menu=True", guest);
            StringAssert.Contains("status=none", guest, "el invitado vuelve al menú sin aviso de error");
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current == null, Mathf.Min(deadline, Time.realtimeSinceStartup + 15f));
            Assert.IsNull(LevelManager.Current, "el anfitrión también vuelve al menú");
        }

        private static IEnumerator CheckStoryBoss(string id, string folder, string outcome, float deadline)
        {
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null &&
                (LevelManager.Current.State == LevelState.Running || Object.FindFirstObjectByType<StoryPlayer>() != null),
                Mathf.Min(deadline, Time.realtimeSinceStartup + 45f));
            var intro = Object.FindFirstObjectByType<StoryPlayer>();
            if (intro != null && intro.IsPlaying)
                intro.Skip();
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null && LevelManager.Current.State == LevelState.Running,
                Mathf.Min(deadline, Time.realtimeSinceStartup + 40f));
            var level = LevelManager.Current;
            Assert.AreEqual(LevelState.Running, level.State);
            Assert.AreEqual(id, level.Data.id);
            var boss = level.StoryBoss;
            Assert.IsNotNull(boss, "el jefe también va en línea (onlineStoryBosses)");
            Assert.AreEqual(4, level.Avatars.Count);
            var guestAvatar = level.Avatars[1];
            Assert.IsNull(guestAvatar.GetComponent<Bots.BotBrain>(), "el cupo 1 es el invitado humano, no un bot");
            // Durante la pelea solo actúa el invitado: los bots del anfitrión quedan quietos para que sus mangos o pedos
            // no tapen los del invitado. Con el dragón cada pedo se atribuye a su animal, así que los bots siguen.
            foreach (var avatar in level.Avatars)
            {
                var brain = avatar.GetComponent<Bots.BotBrain>();
                if (boss.State.Kind == StoryBossKind.Octopus && avatar != guestAvatar && brain != null)
                    brain.enabled = false;
            }
            int guestFarts = 0;
            System.Action<GasSafari.Characters.PlayerAvatar, GasSafari.Characters.FartType, float> onFart =
                (avatar, type, impulse) => guestFarts += avatar == guestAvatar ? 1 : 0;
            GameEvents.OnFart += onFart;
            try
            {
                StoryBossTests.ReachCheckpoint(level, boss.TriggerCheckpoint);
                float fightBy = Mathf.Min(deadline, Time.realtimeSinceStartup + 150f), nextTrace = 0f;
                while (boss.State.Phase < GasSafari.Hazards.BossPhase.Defeated && Time.realtimeSinceStartup < fightBy)
                {
                    if (Time.realtimeSinceStartup >= nextTrace)
                    {
                        nextTrace = Time.realtimeSinceStartup + 10f;
                        var st = boss.State;
                        var raftAt = level.Raft.Body.position;
                        var mangos = new System.Text.StringBuilder();
                        for (int i = 0; i < GasSafari.Hazards.StoryBossState.Pickups; i++)
                            if (st.PickupOn[i])
                                mangos.Append($" {Vector3.ProjectOnPlane(st.PickupPosition[i] - raftAt, Vector3.up).magnitude:F1}m");
                        UnityEngine.Debug.Log($"PV86ONLINETRACE fase={st.Phase} vida={st.Health:F0} municion={st.Ammo} " +
                            $"balsa={raftAt} aAncla={Vector3.ProjectOnPlane(st.Anchor - raftAt, Vector3.up).magnitude:F1}m " +
                            $"v={level.Raft.Body.velocity.magnitude:F1} mangos:{mangos}");
                    }
                    yield return null;
                }
                var state = boss.State;
                var endPhase = state.Phase;
                int guestThrows = boss is GasSafari.Hazards.OctopusEncounter octopus ? octopus.ThrowsBy(guestAvatar) : 0;
                string host = $"{id} {state.Kind} fase={state.Phase} vida={state.Health:F0}/{state.MaxHealth:F0} aciertos={state.Hits} " +
                    $"equipo={state.TeamHits} mangosInvitado={guestThrows} pedosInvitado={guestFarts}";
                File.WriteAllText(Path.Combine(folder, "host-boss.txt"), host);
                UnityEngine.Debug.Log("PV86ONLINE anfitrión " + host);
                Assert.GreaterOrEqual(state.Phase, GasSafari.Hazards.BossPhase.Defeated, host);
                if (state.Kind == StoryBossKind.Octopus)
                    Assert.Greater(guestThrows, 0, "los mangos del invitado llegan al anfitrión: " + host);
                else
                    Assert.Greater(guestFarts, 0, "los pedos del invitado llegan al anfitrión: " + host);

                // Tras el jefe, piloto automático en todos los cupos (como EditorAndBuildFinishW1_1) para llegar a la meta.
                foreach (var avatar in level.Avatars)
                    if (avatar.GetComponent<Bots.BotBrain>() is Bots.BotBrain idle)
                        idle.enabled = true;
                    else
                        RaftSpawner.AttachBot(avatar, new PlayerSlot(0, avatar.PlayerColor, null, null) { IsBot = true, Character = avatar.Character });
                float finishBy = Mathf.Min(deadline, Time.realtimeSinceStartup + 230f);
                float nextLog = 0f;
                while (level.State != LevelState.Finished && level.State != LevelState.Results && Time.realtimeSinceStartup < finishBy)
                {
                    if (Time.realtimeSinceStartup >= nextLog)
                    {
                        nextLog = Time.realtimeSinceStartup + 20f;
                        var p = level.Raft.Body.position;
                        UnityEngine.Debug.Log($"PV86ONLINE balsa ({p.x:F0},{p.y:F0},{p.z:F0}) v={level.Raft.Body.velocity.magnitude:F1} " +
                            $"checkpoint={level.Checkpoints.CurrentIndex} estado={level.State} jefe={boss.State.Phase}");
                    }
                    yield return null;
                }
                Assert.IsTrue(level.State == LevelState.Finished || level.State == LevelState.Results, "la carrera termina tras el jefe");
                yield return OnlineStoryProbe.WaitUntil(() => Services.Progression.Data.FindLevel(id) != null,
                    Mathf.Min(deadline, Time.realtimeSinceStartup + 10f));
                var record = Services.Progression.Data.FindLevel(id);
                Assert.IsNotNull(record, "el anfitrión guarda el progreso");
                UnityEngine.Debug.Log($"PV86ONLINE guardado {id} estrellas={record.stars} mejor={record.best:F1}");
                yield return OnlineStoryProbe.WaitUntil(() => File.Exists(outcome), Mathf.Min(deadline, Time.realtimeSinceStartup + 30f));
                Assert.IsTrue(File.Exists(outcome), "sin informe del invitado");
                string guest = File.ReadAllText(outcome);
                UnityEngine.Debug.Log("PV86ONLINE invitado " + guest);
                StringAssert.Contains("kind=" + state.Kind, guest);
                StringAssert.Contains("bar=True", guest);
                StringAssert.Contains("shots=True", guest);
                StringAssert.Contains("phase=" + endPhase, guest);
                StringAssert.Contains("finished=", guest);
            }
            finally
            {
                GameEvents.OnFart -= onFart;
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
