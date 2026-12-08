using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GasSafari.Tests
{
    public class LobbyOnboardingTests : MenuTestBase
    {
        private Keyboard keyboard;
        private Gamepad pad;
        public static readonly int[] Heights = { 1080, 1200 };

        [UnityTearDown]
        public IEnumerator RemoveDevices()
        {
            foreach (var player in Services.Session.Players.ToArray())
                if (player.Input != null)
                    Object.Destroy(player.Input.gameObject);
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            if (pad != null)
                InputSystem.RemoveDevice(pad);
            LevelFlow.InGameFlow = false;
            LevelFlow.AssistArmed = false;
            SceneLoader.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator KeyboardSolo_At16By9() => SoloWithKeyboard(1080);

        [UnityTest]
        public IEnumerator KeyboardSolo_At16By10() => SoloWithKeyboard(1200);

        [UnityTest]
        public IEnumerator W1_1_ShowsKeyboardControls([ValueSource(nameof(Heights))] int height) =>
            CaptureGameplayControls(height, false);

        [UnityTest]
        public IEnumerator W1_1_ShowsGamepadControls([ValueSource(nameof(Heights))] int height) =>
            CaptureGameplayControls(height, true);

        [UnityTest]
        public IEnumerator W1_1_KeyboardRemindersPauseAndRepeat() => CaptureGameplayControls(1080, false, false);

        private IEnumerator CaptureGameplayControls(int height, bool gamepad, bool capture = true)
        {
            SetGameViewSize(height);
            yield return LoadTitleScene();
            Localization.Set(Localization.SPANISH);
            Data.settings.tips = true;
            Data.settings.seenLevelControlTips = 0;
            Data.seenStoryMoments.Add(StoryMoments.Intro);
            Give("T-0", 1);
            Services.Session.ModeId = ProgressionRules.MODE_STORY;
            Services.Session.RunMode = ProgressionRules.MODE_STORY;
            Services.InputHub.EnableJoining();
            if (gamepad)
            {
                pad = InputSystem.AddDevice<Gamepad>();
                yield return PadPress(GamepadButton.South);
            }
            else
            {
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return KeyPress(Key.Space);
            }
            Assert.AreEqual(1, Services.Session.Players.Count);
            var characters = GameCatalog.Instance.characters;
            Services.Session.Players[0].Character = characters[0];
            for (int i = 1; i < 4; i++)
                Services.Session.AddPlayer(new PlayerSlot(i, Color.white, null, null) { Character = characters[i], IsBot = true });
            Services.InputHub.DisableJoining();
            SceneLoader.LoadLevel(GameCatalog.Instance.FindLevel("W1-1"));

            float deadline = Time.realtimeSinceStartup + 25f;
            while ((SceneLoader.IsLoading || LevelManager.Current == null) && Time.realtimeSinceStartup < deadline)
                yield return null;
            var level = LevelManager.Current;
            Assert.IsNotNull(level);
            level.SkipIntro();
            while (level.State != LevelState.Running && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(LevelState.Running, level.State);
            var hints = Object.FindFirstObjectByType<GameplayControlHints>();
            Assert.IsNotNull(hints);
            var legend = hints.transform.Find("GameplayControls/Controls").GetComponent<LocalizedText>();
            var ability = hints.transform.Find("GameplayControls/Abilities").GetComponent<LocalizedText>();
            StringAssert.Contains(gamepad ? "stick izq." : "WASD o flechas", legend.Label.text);
            // PV-83: la leyenda muestra la tecla que de verdad avanza la balsa.
            StringAssert.Contains(gamepad ? "Empuje: RT" : "Empuje: ↑/W (o Espacio)", legend.Label.text);
            StringAssert.Contains(gamepad ? "Y:" : "F:", ability.Label.text);
            StringAssert.Contains(LocalizedText.Table.Get(characters[0].KeyBase + ".ability_name"), ability.Label.text);
            Assert.AreEqual(0, Data.settings.seenLevelControlTips);
            if (capture)
                yield return Capture(gamepad ? "W1-1-mando" : "W1-1-teclado", height == 1080 ? "16x9" : "16x10", height, "PV-82");
            float tipDeadline = Time.realtimeSinceStartup + 8f;
            while (Data.settings.seenLevelControlTips == 0 && Time.realtimeSinceStartup < tipDeadline)
                yield return null;
            Assert.AreEqual(1, Data.settings.seenLevelControlTips);
            StringAssert.Contains("habilidad", legend.Label.text);
            if (!capture)
            {
                const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
                var remaining = typeof(GameplayControlHints).GetField("remaining", Fields);
                var reminder = typeof(GameplayControlHints).GetField("reminderIn", Fields);
                remaining.SetValue(hints, 0f);
                yield return null;
                Assert.IsFalse(legend.transform.parent.gameObject.activeSelf);

                reminder.SetValue(hints, 0f);
                level.SetPaused(true);
                yield return null;
                Assert.IsFalse(legend.transform.parent.gameObject.activeSelf);
                level.SetPaused(false);
                yield return null;
                Assert.IsTrue(legend.transform.parent.gameObject.activeSelf);
                StringAssert.Contains("↑/W avanza", legend.Label.text);
                Assert.Greater((float)remaining.GetValue(hints), 9f, "la pista debe durar 10 segundos");

                remaining.SetValue(hints, 0f);
                yield return null;
                Data.settings.tips = false;
                reminder.SetValue(hints, 0f);
                yield return null;
                Assert.IsFalse(legend.transform.parent.gameObject.activeSelf);
                Data.settings.tips = true;
                yield return null;
                StringAssert.Contains("Súper Pedo", legend.Label.text);
            }
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
            App = MenuApp.Current;
        }

        private IEnumerator SoloWithKeyboard(int height)
        {
            SetGameViewSize(height);
            yield return LoadTitleScene();
            var main = App.Get<MainMenuScreen>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            string ratio = height == 1080 ? "16x9" : "16x10";

            Data.settings.seenHowToPlayHint = false;
            App.GoTo<MainMenuScreen>();
            Assert.IsTrue(main.transform.Find("FirstVisitHint").gameObject.activeSelf);
            Assert.IsTrue(Data.settings.seenHowToPlayHint);
            yield return null;
            yield return KeyPress(Key.DownArrow);
            Assert.AreSame(main.HelpButton.gameObject, EventSystem.current.currentSelectedGameObject);
            yield return KeyPress(Key.Enter);
            Assert.IsInstanceOf<HowToPlayScreen>(App.Top);
            yield return Capture("Como-jugar", ratio, height);
            yield return KeyPress(Key.Escape);
            Assert.AreSame(main, App.Top);
            Assert.IsFalse(main.transform.Find("FirstVisitHint").gameObject.activeSelf);

            Data.seenStoryMoments.Add(StoryMoments.Intro);
            Give("T-0", 1);
            Services.Session.ModeId = ProgressionRules.MODE_STORY;
            var lobby = App.Push<LobbyScreen>();
            Assert.AreEqual("select.status.join", Status(lobby).Key);
            Assert.IsFalse(lobby.StartButton.interactable);
            yield return Capture("Lobby-vacio", ratio, height);

            yield return KeyPress(Key.Space);
            Assert.AreEqual(1, lobby.HumanCount);
            var human = lobby.Columns[0];
            var original = human.Character;
            Assert.AreEqual("select.choosing", human.SeatStatus.Key);
            Assert.AreEqual("select.status.choose", Status(lobby).Key);
            Assert.IsFalse(lobby.SoloButton.interactable);
            yield return Capture("Lobby-un-jugador", ratio, height);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return KeyPress(Key.RightArrow);
            Assert.AreNotSame(original, human.Character);
            yield return KeyPress(Key.Enter);
            Assert.IsTrue(lobby.StartButton.interactable);
            Assert.IsTrue(lobby.SoloButton.interactable);
            Assert.IsFalse(lobby.IsStarting);
            Assert.AreEqual("select.confirmed", human.SeatStatus.Key);
            var chosen = human.Character;
            var slot = human.Slot;
            lobby.DifficultyButton.onClick.Invoke();
            var difficulty = Services.Session.Difficulty;
            yield return KeyPress(Key.LeftArrow);
            Assert.AreSame(lobby.SoloButton.gameObject, EventSystem.current.currentSelectedGameObject);
            yield return KeyPress(Key.Enter);
            Assert.AreEqual(3, lobby.BotCount);
            Assert.AreSame(slot, human.Slot);
            Assert.AreSame(chosen, human.Character);
            Assert.AreSame(difficulty, Services.Session.Difficulty);
            Assert.AreEqual(4, lobby.Columns.Select(c => c.Character).Distinct().Count());
            yield return Capture("Lobby-jugar-solo", ratio, height);

            yield return new WaitForSecondsRealtime(1f);
            var map = (WorldMapScreen)App.Top;
            var node = map.Nodes.First(n => n.Level.id == "W1-1");
            node.Button.onClick.Invoke();
            var sheet = (LevelSheetScreen)App.Top;
            sheet.PlayButton.onClick.Invoke();
            float until = Time.realtimeSinceStartup + 25f;
            while ((SceneLoader.IsLoading || LevelManager.Current == null) && Time.realtimeSinceStartup < until)
                yield return null;
            var level = LevelManager.Current;
            Assert.IsNotNull(level);
            Assert.AreEqual("W1-1", level.Data.id);
            Assert.AreEqual(4, level.Avatars.Count);
            level.SkipIntro();
            var pause = Object.FindFirstObjectByType<PauseController>();
            Assert.IsNotNull(pause);
            yield return KeyPress(Key.Escape);
            Assert.IsTrue(pause.IsOpen);
            var menu = Object.FindFirstObjectByType<PauseMenu>();
            menu.transform.Find("Panel/Box/Button_help").GetComponent<Button>().onClick.Invoke();
            var help = Object.FindFirstObjectByType<HowToPlayScreen>();
            Assert.IsNotNull(help);
            Localization.Set(Localization.ENGLISH);
            Assert.AreEqual("How to play", help.transform.Find("Guide/Title").GetComponent<LocalizedText>().Label.text);
            yield return null;
            yield return null;
            Assert.AreSame(help.FirstSelected.gameObject, EventSystem.current.currentSelectedGameObject);
            yield return KeyPress(Key.Escape);
            Assert.IsTrue(pause.IsOpen);
            Assert.IsFalse(OptionsOverlay.IsOpen);
            pause.Close();
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
            App = MenuApp.Current;
        }

        [UnityTest]
        public IEnumerator GamepadSouth_JoinsAndConfirms_ThenStartStarts()
        {
            yield return LoadTitleScene();
            pad = InputSystem.AddDevice<Gamepad>();
            Services.Session.ModeId = ProgressionRules.MODE_STORY;
            Data.seenStoryMoments.Add(StoryMoments.Intro);
            var lobby = App.Push<LobbyScreen>();
            Assert.IsTrue(lobby.AddBot());
            var bot = lobby.Columns[0].Slot;
            yield return PadPress(GamepadButton.South);
            Assert.AreEqual(1, lobby.HumanCount);
            Assert.AreSame(bot, lobby.Columns[0].Slot);
            var human = lobby.Columns[1];
            var original = human.Character;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return PadPress(GamepadButton.DpadRight);
            Assert.AreNotSame(original, human.Character);
            yield return PadPress(GamepadButton.Start);
            Assert.IsFalse(lobby.IsStarting);
            yield return PadPress(GamepadButton.South);
            Assert.IsTrue(lobby.CanStart);
            yield return PadPress(GamepadButton.Start);
            Assert.IsTrue(lobby.IsStarting);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsInstanceOf<WorldMapScreen>(App.Top);
        }

        private static LocalizedText Status(LobbyScreen lobby) =>
            lobby.transform.Find("Status").GetComponent<LocalizedText>();

        private IEnumerator LoadTitleScene()
        {
            Object.Destroy(App.gameObject);
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
            yield return null;
            yield return null;
            App = MenuApp.Current;
        }

        private IEnumerator KeyPress(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private IEnumerator PadPress(GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
        }

        private static void SetGameViewSize(int height)
        {
#if UNITY_EDITOR
            if (Application.isBatchMode)
                return;
            var helper = Type.GetType("GasSafari.Editor.MenuScreenshots, GasSafari.Editor", true);
            helper.GetMethod("SetGameViewSize", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { 1920, height });
#endif
        }

        private static IEnumerator Capture(string name, string ratio, int height, string revision = "PV-79")
        {
#if UNITY_EDITOR
            if (Application.isBatchMode)
                yield break;
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                Assert.AreEqual(new Vector2Int(1920, height), new Vector2Int(texture.width, texture.height));
                string directory = "Screenshots/" + revision;
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, $"{revision}-{name}-{ratio}.png"), texture.EncodeToPNG());
            }
            finally
            {
                Object.Destroy(texture);
            }
#else
            yield break;
#endif
        }
    }
}
