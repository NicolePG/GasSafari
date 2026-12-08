using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // PV-83: entrada → movimiento de la balsa en el editor, con el mismo medidor que usa el ejecutable
    // ("-gassafari-latency"). Explícita: escribe Screenshots/PV-83/latency_editor.txt.
    [Explicit]
    public class InputLatencyTests : MenuTestBase
    {
        private Keyboard keyboard;

        [UnityTearDown]
        public IEnumerator RemoveDevices()
        {
            foreach (var player in Services.Session.Players.ToArray())
                if (player.Input != null)
                    Object.Destroy(player.Input.gameObject);
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            LevelFlow.InGameFlow = false;
            SceneLoader.Dispose();
            yield return null;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator W1_1_KeyboardLatency()
        {
            Object.Destroy(App.gameObject);
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
            yield return null;
            yield return null;
            App = MenuApp.Current;
            Data.seenStoryMoments.Add(StoryMoments.Intro);
            Data.settings.tips = false;
            Services.InputHub.EnableJoining();
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Services.InputHub.DisableJoining();
            Assert.AreEqual(1, Services.Session.Players.Count);
            Services.Session.Players[0].Character = GameCatalog.Instance.characters[0];
            SceneLoader.LoadLevel(GameCatalog.Instance.FindLevel("W1-1"));
            float deadline = Time.realtimeSinceStartup + 30f;
            while ((SceneLoader.IsLoading || LevelManager.Current == null) && Time.realtimeSinceStartup < deadline)
                yield return null;
            var level = LevelManager.Current;
            level.SkipIntro();
            while (level.State != LevelState.Running && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForSecondsRealtime(1f);

            var report = new List<string>();
            yield return InputLatencyProbe.Measure(level.Avatars[0], level.Raft, keyboard, report);
            Directory.CreateDirectory("Screenshots/PV-83");
            File.WriteAllLines("Screenshots/PV-83/latency_editor.txt", report);
            foreach (string line in report)
                Debug.Log(line);
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
        }
    }
}
