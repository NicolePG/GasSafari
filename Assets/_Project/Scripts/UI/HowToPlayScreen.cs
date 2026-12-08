using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GasSafari.UI
{
    public class HowToPlayScreen : MenuScreen
    {
        private sealed class BackControl : MonoBehaviour, ICancelHandler
        {
            internal HowToPlayScreen Screen;
            public void OnCancel(BaseEventData eventData) => Screen.OnCancel(eventData);
        }

        private static readonly string[] Actions =
        {
            "seat", "aim", "fart", "charge", "ability", "grab", "jump", "super", "ping", "pause"
        };

        private Button back;
        private LocalizedText runControls;
        private LocalizedText runAbilities;
        public override Selectable FirstSelected => back;

        public override void OnShow()
        {
            App.Select(back);
            RefreshRunControls();
        }

        private void OnEnable() => Core.Localization.Changed += RefreshRunControls;
        private void OnDisable() => Core.Localization.Changed -= RefreshRunControls;

        private void RefreshRunControls()
        {
            if (runControls == null)
                return;
            var player = GameplayControlHints.FirstLocal();
            if (player == null)
                return;
            runControls.SetLiteral(GameplayControlHints.Legend(player));
            var names = new System.Text.StringBuilder();
            GameplayControlHints.AppendAbilities(names);
            runAbilities.SetLiteral(names.ToString());
        }

        protected override void Build()
        {
            var panel = UiFactory.Panel(Root, "Guide", "Panel_Dark");
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1620f, 990f), Vector2.zero);
            var body = panel.transform;
            Label(body, "Title", "help.title", 64f, UiFactory.Gold, 55f, 28f, 1510f, 80f).Outlined();
            if (Level.LevelManager.Current != null && GameplayControlHints.FirstLocal() != null)
            {
                runControls = Label(body, "RunControls", null, 29f, UiFactory.Cream, 75f, 105f, 1470f, 37f);
                runAbilities = Label(body, "RunAbilities", null, 24f, UiFactory.Gold, 75f, 143f, 1470f, 36f);
            }
            else
            {
                Label(body, "Goal", "help.goal", 32f, UiFactory.Cream, 75f, 109f, 1470f, 70f);
            }

            var table = UiFactory.Rect("Controls", body);
            UiFactory.Place(table, new Vector2(0f, 1f), new Vector2(1470f, 470f), new Vector2(75f, -186f));
            BuildRow(table, "header", 0);
            for (int i = 0; i < Actions.Length; i++)
                BuildRow(table, Actions[i], i + 1);

            Label(body, "Meters", "help.meters", 30f, UiFactory.Cream, 75f, 672f, 1470f, 72f);
            Label(body, "Crew", "help.crew", 30f, UiFactory.Cream, 75f, 748f, 1470f, 76f);
            Label(body, "Remap", "help.remap", 25f, UiFactory.Muted, 75f, 826f, 1470f, 39f);

            back = UiFactory.MakeButton(body, "Back", "ui.back", ButtonStyle.Blue, new Vector2(330f, 80f), App.Back, 38f);
            UiFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(330f, 80f), new Vector2(0f, 26f));
            back.gameObject.AddComponent<BackControl>().Screen = this;
        }

        private static void BuildRow(Transform table, string id, int index)
        {
            bool header = index == 0;
            var tint = header ? new Color(0.19f, 0.27f, 0.35f) :
                index % 2 == 0 ? new Color(0.11f, 0.16f, 0.22f) : new Color(0.08f, 0.12f, 0.18f);
            var row = UiFactory.Picture(table, id, (Sprite)null, tint, false);
            UiFactory.Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(1470f, 42f), new Vector2(0f, -42f * index));
            Color color = header ? UiFactory.Gold : UiFactory.Cream;
            string key = "help.controls." + id;
            Label(row.transform, "Action", key + ".action", 29f, color, 25f, 1f, 490f, 40f);
            Label(row.transform, "Keyboard", key + ".keyboard", 29f, color, 520f, 1f, 340f, 40f);
            Label(row.transform, "Gamepad", key + ".gamepad", 29f, color, 865f, 1f, 580f, 40f);
        }

        private static LocalizedText Label(Transform parent, string name, string key, float size, Color color,
            float x, float y, float width, float height)
        {
            var alignment = name == "Title" ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            var style = name == "Title" ? FontStyles.Bold : FontStyles.Normal;
            var label = UiFactory.Label(parent, name, key, size, alignment, color, style);
            UiFactory.Place(label.Label.rectTransform, new Vector2(0f, 1f), new Vector2(width, height), new Vector2(x, -y));
            return label;
        }
    }
}
