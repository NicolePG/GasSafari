using System.Collections;
using System.IO;
using System.Linq;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.UI;
using NUnit.Framework;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public sealed class StoryCheckpointTests : MenuTestBase
    {
        private static readonly string[] Levels = { "W1-1", "W1-2", "W1-3" };
        private const string CaptureFolder = "Screenshots/PV-85";
        private Keyboard keyboard;

        [UnityTest]
        public IEnumerator FirstStoryLevelAlwaysPlaysWithoutChangingProgress()
        {
            Give("W1-1", 3, 1, 120f);
            Data.seenStoryMoments.Add(StoryMoments.Intro);
            yield return JoinKeyboard();
            for (int attempt = 0; attempt < 2; attempt++)
            {
                yield return StartStory();
                var level = LevelManager.Current;
                var intro = Object.FindFirstObjectByType<StoryPlayer>();
                Assert.IsNotNull(intro);
                Assert.IsTrue(intro.IsPlaying);
                Assert.AreEqual(LevelState.Intro, level.State);
                Assert.IsFalse(level.Timer.IsRunning);
                Assert.IsTrue(intro.GetComponentsInChildren<TMP_Text>().Any(x => x.text.Contains("OMITIR")));
                yield return PressEnterToSkip();
                yield return WaitUntil(() => level.State == LevelState.Countdown, 4f);
                Assert.AreEqual(LevelState.Countdown, level.State);
                Assert.IsFalse(level.Timer.IsRunning);
                if (attempt == 0)
                    Assert.IsNotNull(GameObject.Find("StoryHazardsWarning"));
                Assert.AreEqual(3, Data.FindLevel("W1-1").stars);
                Assert.AreEqual(1, Data.FindLevel("W1-1").mangos);
            }
        }

        [UnityTest]
        public IEnumerator PackRisesAtFirstCheckpointAndRetreats([ValueSource(nameof(Levels))] string id)
        {
            Services.Session.RunMode = ProgressionRules.MODE_STORY;
            yield return SceneManager.LoadSceneAsync(Catalog.FindLevel(id).sceneName);
            var level = LevelManager.Current;
            yield return WaitUntil(() => level.State == LevelState.Running, 10f);
            Assert.AreEqual(LevelState.Running, level.State);
            var encounter = level.Crocodiles;
            Assert.IsNotNull(encounter);
            Assert.Zero(encounter.VisibleCount);
            ReachFirstCheckpoint(level);
            Assert.AreEqual(id == "W1-3" ? 3 : 2, encounter.VisibleCount);
            CheckSnapshot(encounter);
            yield return new WaitForSeconds(level.Raft.Balance.crocodileChaseTime + 1.2f);
            Assert.Zero(encounter.VisibleCount);
            level.Checkpoints.Reach(level.Checkpoints.Active[1], level.Raft);
            Assert.Zero(encounter.VisibleCount, "el grupo aparece una sola vez por carrera");
        }

        private static void CheckSnapshot(CrocodileEncounter encounter)
        {
            using var writer = new FastBufferWriter(128, Allocator.Temp);
            var buffer = writer;
            CrocodileEncounter.WriteSnapshot(encounter, ref buffer);
            using var reader = new FastBufferReader(buffer, Allocator.Temp);
            var packet = reader;
            CrocodileEncounter.ReadSnapshot(null, ref packet);
            Assert.AreEqual(buffer.Length, packet.Position, "el cliente puede consumir los estados del grupo");
        }

        [UnityTest, Explicit("Capturas 16:9 y 16:10 de Historia y el primer encuentro"), Timeout(150000)]
        public IEnumerator CaptureStoryAndCrocodiles()
        {
            Directory.CreateDirectory(CaptureFolder);
            yield return JoinKeyboard();
            yield return StartStory();
            yield return new WaitForSecondsRealtime(0.65f);
            yield return TutorialCaptureTests.Capture("PV-85-Historia-16x9", 1920, 1080, CaptureFolder);
            yield return TutorialCaptureTests.Capture("PV-85-Historia-16x10", 1920, 1200, CaptureFolder);
            yield return PressEnterToSkip();
            var level = LevelManager.Current;
            yield return WaitUntil(() => level.State == LevelState.Running, 10f);
            Assert.AreEqual(LevelState.Running, level.State);
            yield return WaitUntil(() => GameObject.Find("StoryHazardsWarning") == null, 7f);
            ReachFirstCheckpoint(level);
            var camera = Camera.main;
            camera.GetComponent<Cinemachine.CinemachineBrain>().enabled = false;
            var forward = level.Raft.transform.forward;
            var focus = level.Raft.transform.position - forward * 2f;
            camera.transform.position = focus - forward * 5.5f + Vector3.up * 11f;
            camera.transform.LookAt(focus);
            camera.fieldOfView = 55f;
            var hud = Object.FindFirstObjectByType<LevelHud>();
            yield return new WaitForSecondsRealtime(1f);
            yield return WaitUntil(() => !hud.EventText.IsShowing, 1f);
            Assert.Greater(level.Crocodiles.VisibleCount, 0);
            Assert.IsNotNull(GameObject.Find("CrocodileCheckpointIcon"));
            var controls = GameObject.Find("GameplayControls");
            Assert.IsTrue(controls.GetComponentsInChildren<TMP_Text>().Any(x => x.text.Contains("Cocodrilos") && x.text.Contains("Espacio")));
            yield return TutorialCaptureTests.Capture("PV-85-Cocodrilos-16x9", 1920, 1080, CaptureFolder);
            yield return TutorialCaptureTests.Capture("PV-85-Cocodrilos-16x10", 1920, 1200, CaptureFolder);
            yield return new WaitForEndOfFrame();
            var overlay = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(CaptureFolder, "PV-85-HUD.png"), overlay.EncodeToPNG());
            Object.Destroy(overlay);
        }

        private IEnumerator JoinKeyboard()
        {
            Services.InputHub.EnableJoining();
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Services.InputHub.DisableJoining();
            Assert.AreEqual(1, Services.Session.Players.Count);
            Services.Session.Players[0].Character = Catalog.characters[0];
        }

        private IEnumerator StartStory()
        {
            Services.Session.ModeId = Services.Session.RunMode = ProgressionRules.MODE_STORY;
            SceneLoader.LoadLevel(Catalog.FindLevel("W1-1"));
            yield return WaitUntil(() => !SceneLoader.IsLoading && LevelManager.Current != null &&
                Object.FindFirstObjectByType<StoryPlayer>() != null, 15f);
            Assert.IsFalse(SceneLoader.IsLoading);
        }

        private IEnumerator PressEnterToSkip()
        {
            yield return new WaitForSecondsRealtime(StoryPlayer.SKIP_GRACE + 0.05f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        internal static void ReachFirstCheckpoint(LevelManager level)
        {
            var point = level.Checkpoints.Active[1];
            var raft = level.Raft;
            raft.GetComponent<RaftFlowReceiver>().enabled = false;
            raft.Body.velocity = Vector3.zero;
            raft.Body.position = point.transform.position;
            raft.Body.rotation = point.transform.rotation;
            raft.transform.SetPositionAndRotation(raft.Body.position, raft.Body.rotation);
            Physics.SyncTransforms();
            level.Checkpoints.Reach(point, raft);
        }

        private static IEnumerator WaitUntil(System.Func<bool> ready, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        [UnityTearDown]
        public IEnumerator LeaveLevel()
        {
            LevelFlow.InGameFlow = false;
            foreach (var slot in Services.Session.Players.ToArray())
                if (slot.Input != null)
                    Object.Destroy(slot.Input.gameObject);
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            SceneLoader.Dispose();
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
        }
    }
}
