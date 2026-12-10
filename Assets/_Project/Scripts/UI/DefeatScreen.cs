using GasSafari.Level;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GasSafari.UI
{
    // Cartel de derrota (PV-86): «¡Perdiste!», una línea de explicación y «Volver al menú», con vuelta automática a los
    // AutoSeconds. Enter, Espacio, A/Cruz o Start vuelven antes. En línea, el anfitrión decide y cada uno sale de la sala
    // limpio (el anfitrión espera un poco más para que los invitados salgan primero).
    internal sealed class DefeatScreen : MonoBehaviour
    {
        internal const float AutoSeconds = 6f;
        private const float HostExtraSeconds = 1f;

        private LevelManager level;
        private DefeatWatch watch;
        private CanvasGroup group;
        private LocalizedText countdown;
        private Button button;
        private float remaining = -1f;
        private bool leaving;

        internal bool IsVisible => remaining >= 0f;
        internal float Remaining => remaining;

        internal static DefeatScreen Create(Transform parent, LevelManager manager)
        {
            var canvas = UiFactory.CreateCanvas("DefeatScreen", 950, parent);
            canvas.overrideSorting = true;
            var screen = canvas.gameObject.AddComponent<DefeatScreen>();
            screen.level = manager;
            screen.Build(canvas.transform);
            return screen;
        }

        private void Build(Transform root)
        {
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            UiFactory.Stretch(UiFactory.Picture(root, "Dim", (Sprite)null, new Color(0.05f, 0.02f, 0.08f, 0.78f), false).rectTransform);

            var panel = UiFactory.Panel(root, "Panel");
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1100f, 560f), Vector2.zero);

            var title = UiFactory.Label(panel.transform, "Title", "defeat.title", 120f, TextAlignmentOptions.Center,
                new Color(1f, 0.35f, 0.25f), FontStyles.Bold).Outlined(0.3f);
            UiFactory.Region(title.Label.rectTransform, new Vector2(0f, 0.66f), new Vector2(1f, 0.96f));
            var body = UiFactory.Label(panel.transform, "Body", "defeat.body", 36f, TextAlignmentOptions.Center, UiFactory.Ink);
            UiFactory.Region(body.Label.rectTransform, new Vector2(0f, 0.44f), new Vector2(1f, 0.66f), new Vector4(50f, 50f, 0f, 0f));
            button = UiFactory.MakeButton(panel.transform, "Menu", "defeat.menu", ButtonStyle.Green, new Vector2(520f, 110f), Leave);
            UiFactory.Place((RectTransform)button.transform, new Vector2(0.5f, 0.24f), new Vector2(520f, 110f), Vector2.zero);
            countdown = UiFactory.Label(panel.transform, "Countdown", null, 28f, TextAlignmentOptions.Center, UiFactory.Muted);
            UiFactory.Region(countdown.Label.rectTransform, new Vector2(0f, 0.02f), new Vector2(1f, 0.12f));
        }

        private void Update()
        {
            if (watch == null)
            {
                if (level == null || level.Defeat == null)
                    return;
                watch = level.Defeat;
                watch.Defeated += Show;
                if (watch.IsDefeated)
                    Show();
            }
            if (remaining < 0f || leaving)
                return;
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 3f);
            remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
            countdown.SetLiteral(LocalizedText.Table.Format("defeat.auto", Mathf.CeilToInt(remaining), ConfirmKey()));
            if (remaining <= 0f || ConfirmPressed())
                Leave();
        }

        private void OnDestroy()
        {
            if (watch != null)
                watch.Defeated -= Show;
        }

        private void Show()
        {
            if (remaining >= 0f)
                return;
            bool host = level.Defeat != null && level.Defeat.ReturnToMenu != null && !level.IsReplica;
            remaining = AutoSeconds + (host ? HostExtraSeconds : 0f);
            group.interactable = group.blocksRaycasts = true;
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        private static bool ConfirmPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame))
                return true;
            foreach (var pad in Gamepad.all)
                if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)
                    return true;
            return false;
        }

        private static string ConfirmKey()
        {
            var slot = GameplayControlHints.FirstLocal();
            var table = LocalizedText.Table;
            if (slot == null || slot.Input == null)
                return table.Get("input.enter");
            var kind = InputGlyphs.KindOf(slot.Input);
            return kind == InputDeviceKind.Keyboard ? table.Get("input.enter")
                : table.Get(kind == InputDeviceKind.PlayStation ? "input.cross" : "input.a");
        }

        // Vuelve al menú principal (en línea, por la salida limpia de la sala).
        private void Leave()
        {
            if (leaving || remaining < 0f)
                return;
            leaving = true;
            Time.timeScale = 1f;
            var online = level.Defeat != null ? level.Defeat.ReturnToMenu : null;
            if (online != null)
                online();
            else
                SceneLoader.LoadMenu(MenuRequest.Start.MainMenu);
        }
    }
}
