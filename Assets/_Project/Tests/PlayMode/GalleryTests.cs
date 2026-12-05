using System.Collections;
using System.IO;
using GasSafari.Core;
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

namespace GasSafari.Tests
{
    public class GalleryTests : MenuTestBase
    {
        [UnityTest]
        public IEnumerator GalleryReadsSavedUnlocksAndNavigatesWithKeyboardAndGamepad()
        {
            MenuRequest.StartAt = MenuRequest.Start.MainMenu;
            yield return SceneManager.LoadSceneAsync("01_Titulo");
            yield return null;
            yield return null;
            App = MenuApp.Current;
            var menu = App.Get<MainMenuScreen>();
            var bought = Catalog.InCategory(CosmeticCategory.Raft).Find(item => item.source == CosmeticSource.Price);
            Data.frijolitos = bought.price;
            Assert.IsTrue(Services.Cosmetics.TryBuy(bought));
            Data.seenStoryMoments.Add(StoryMoments.Intro);
            Data.achievements.Add("first_fart");
            Give("W1-1", 0, 7);
            Give("W1-2", 0, 7);
            Give("W1-3", 0, 7);
            Give("W1-4", 0, 1);

            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                menu.GalleryButton.onClick.Invoke();
                yield return null;
                yield return null;
                Assert.IsInstanceOf<GalleryScreen>(App.Top);
                var gallery = (GalleryScreen)App.Top;
                Assert.IsNotNull(Entry(gallery, CosmeticsService.DEFAULT_HAT));
                Assert.IsNull(Entry(gallery, "hat_pirate_hat"));
                Assert.AreEqual("Tab0", EventSystem.current.currentSelectedGameObject.name);
                yield return KeyPress(keyboard, Key.RightArrow);
                Assert.AreEqual("Tab1", EventSystem.current.currentSelectedGameObject.name);
                yield return PadPress(pad, GamepadButton.South);
                Assert.IsNotNull(Entry(gallery, bought.id));
                yield return PadPress(pad, GamepadButton.DpadDown);
                Assert.AreEqual("Entry_" + CosmeticsService.DEFAULT_RAFT, EventSystem.current.currentSelectedGameObject.name);
                yield return PadPress(pad, GamepadButton.DpadDown);
                Assert.AreEqual("Entry_" + bought.id, EventSystem.current.currentSelectedGameObject.name);

                var preview = gallery.GetComponentInChildren<ShopPreview>();
                Assert.IsNotNull(preview.Current);
                yield return new WaitForEndOfFrame();
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, "M10-05-Galeria.png"), shot.EncodeToPNG());
                Object.Destroy(shot);

                Tab(gallery, 2).onClick.Invoke();
                Assert.IsTrue(gallery.transform.Find("Items/Empty").gameObject.activeInHierarchy);
                Tab(gallery, 3).onClick.Invoke();
                var story = Entry(gallery, StoryMoments.Intro);
                Assert.IsNotNull(story);
                Assert.IsNull(Entry(gallery, StoryMoments.World6Secret));
                story.GetComponent<Button>().onClick.Invoke();
                var player = Object.FindFirstObjectByType<StoryPlayer>();
                Assert.IsNotNull(player);
                player.Skip();
                yield return null;
                yield return null;
                Assert.AreEqual(1, Data.seenStoryMoments.Count);
                Tab(gallery, 4).onClick.Invoke();
                Assert.IsNotNull(Entry(gallery, "first_fart"));
                Tab(gallery, 5).onClick.Invoke();
                Assert.IsNotNull(Entry(gallery, "W1"));
                Assert.IsNull(Entry(gallery, "W2"));
                Entry(gallery, "W1").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual("mus_w1", Services.Music.CurrentId);
                Localization.Set(Localization.ENGLISH);
                Assert.AreEqual("Extras gallery", gallery.transform.Find("Title").GetComponent<LocalizedText>().Label.text);
                yield return PadPress(pad, GamepadButton.East);
                Assert.AreSame(menu, App.Top);
                Assert.AreEqual("mus_title", Services.Music.CurrentId);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(pad);
            }
        }

        private static Button Tab(GalleryScreen screen, int index) => screen.transform.Find("Tabs/Tab" + index).GetComponent<Button>();

        private static GameObject Entry(GalleryScreen screen, string id)
        {
            foreach (var row in screen.GetComponentsInChildren<Button>())
                if (row.name == "Entry_" + id)
                    return row.gameObject;
            return null;
        }

        private static IEnumerator KeyPress(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private static IEnumerator PadPress(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
        }
    }
}
