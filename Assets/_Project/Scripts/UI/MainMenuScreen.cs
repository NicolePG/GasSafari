using UnityEngine;
using UnityEngine.UI;

namespace GasSafari.UI
{
    // Menú principal (docs/07 §1): botones verticales grandes sobre la balsa en la piscina del zoológico.
    public class MainMenuScreen : MenuScreen
    {
        private static readonly Vector2 ButtonSize = new Vector2(620f, 73f);

        private Button play;
        private Button help;
        private Button shop;
        private Button achievements;
        private Button gallery;
        private Button options;
        private Button credits;
        private Button quit;
        private GameObject firstVisitHint;

        public override bool DimBackground => false;
        public override Selectable FirstSelected => play;
        public Button PlayButton => play;
        public Button HelpButton => help;
        public Button ShopButton => shop;
        public Button AchievementsButton => achievements;
        public Button GalleryButton => gallery;
        public Button OptionsButton => options;
        public Button CreditsButton => credits;
        public Button QuitButton => quit;

        protected override void Build()
        {
            var logo = UiFactory.Picture(Root, "Logo", "Logo_GasSafari", Color.white);
            UiFactory.Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(640f, 320f), new Vector2(170f, -14f));

            const float gap = 10f;
            var list = UiFactory.VerticalList(Root, "Buttons", gap, TextAnchor.UpperCenter);
            var rect = (RectTransform)list.transform;
            UiFactory.Place(rect, new Vector2(0f, 0f), new Vector2(ButtonSize.x, 8 * ButtonSize.y + 7 * gap), new Vector2(180f, 40f));

            play = Add(list, "Play", "menu.play", ButtonStyle.Green, () => App.Push<ModeSelectScreen>());
            help = Add(list, "Help", "help.title", ButtonStyle.Blue, () => App.Push<HowToPlayScreen>());
            shop = Add(list, "Shop", "menu.shop", ButtonStyle.Blue, () => App.Push<ShopScreen>());
            achievements = Add(list, "Achievements", "menu.achievements", ButtonStyle.Blue, () => App.Push<AchievementsScreen>());
            gallery = Add(list, "Gallery", "menu.gallery", ButtonStyle.Blue, () => App.Push<GalleryScreen>());
            options = Add(list, "Options", "menu.options", ButtonStyle.Blue, () => App.Push<OptionsScreen>());
            credits = Add(list, "Credits", "menu.credits", ButtonStyle.Blue, () => App.Push<CreditsScreen>());
            quit = Add(list, "Quit", "menu.quit", ButtonStyle.Red, () => App.Confirm("menu.quit_confirm", QuitGame));
            UiFactory.LinkVertical(play, help, shop, achievements, gallery, options, credits, quit);

            var hint = UiFactory.Panel(Root, "FirstVisitHint", "Panel_Dark");
            UiFactory.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(850f, 76f), new Vector2(-55f, 40f));
            var text = UiFactory.Label(hint.transform, "Label", "help.first_visit", 32f, color: UiFactory.Cream);
            UiFactory.Stretch(text.Label.rectTransform, 10f);
            hint.raycastTarget = false;
            firstVisitHint = hint.gameObject;
        }

        public override void OnShow()
        {
            var progression = Core.Services.Progression;
            bool showHint = progression != null && !progression.Data.settings.seenHowToPlayHint;
            firstVisitHint.SetActive(showHint);
            if (!showHint)
                return;
            progression.Data.settings.seenHowToPlayHint = true;
            progression.Save();
        }

        private static Button Add(VerticalLayoutGroup list, string name, string key, ButtonStyle style, UnityEngine.Events.UnityAction onClick) =>
            UiFactory.MakeButton(list.transform, name, key, style, ButtonSize, onClick, 48f);

        // En el menú principal Cancelar pregunta si se quiere salir.
        public override bool HandleCancel()
        {
            App.Confirm("menu.quit_confirm", QuitGame);
            return true;
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
