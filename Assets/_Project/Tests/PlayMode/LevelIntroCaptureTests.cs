using System.Collections;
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
    // PV-83: el cartel de inicio aparece al cargar W1-1 y se va solo; captura en Screenshots/PV-83. Explícita.
    [Explicit]
    public class LevelIntroCaptureTests : MenuTestBase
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

        [UnityTest, Timeout(180000)]
        public IEnumerator W1_1_ShowsTheIntroBanner()
        {
            Object.Destroy(App.gameObject);
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
            yield return null;
            yield return null;
            App = MenuApp.Current;
            Data.seenStoryMoments.Add(StoryMoments.Intro);
            Services.InputHub.EnableJoining();
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Services.InputHub.DisableJoining();
            Services.Session.Players[0].Character = GameCatalog.Instance.characters[0];
            SceneLoader.LoadLevel(GameCatalog.Instance.FindLevel("W1-1"));
            float deadline = Time.realtimeSinceStartup + 30f;
            LevelIntroBanner banner = null;
            while (banner == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                banner = Object.FindFirstObjectByType<LevelIntroBanner>();
            }
            Assert.IsNotNull(banner, "el cartel aparece al empezar");
            yield return new WaitForSecondsRealtime(0.8f);
            Directory.CreateDirectory("Screenshots/PV-83");
            yield return TutorialCaptureTests.Capture("nivel_intro_W1-1", 1920, 1080, "Screenshots/PV-83");
            yield return new WaitForSecondsRealtime(LevelIntroBanner.DURATION);
            Assert.IsTrue(banner == null, "se va solo");
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
        }
    }
}
