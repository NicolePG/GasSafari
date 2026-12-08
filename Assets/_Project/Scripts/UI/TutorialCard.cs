using System.Collections.Generic;
using System.Text;
using GasSafari.Core;
using GasSafari.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GasSafari.UI
{
    // Cartel del tutorial (docs/07 §8, PV-83): franja superior con "Paso N de M", un objetivo, la tecla real de cada
    // jugador (animada) y una ayuda corta. Al cumplir el paso muestra "¡Bien hecho!"; sin entrada 4 s, parpadea.
    // Entra con escala 0 → 1.2 → 1 en 0.25 s y sale con fade en 0.4 s (docs/07 §3).
    public class TutorialCard : MonoBehaviour
    {
        private const float IN_TIME = 0.25f;
        private const float OUT_TIME = 0.4f;
        private const float ICON_SIZE = 58f;

        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text buttons;

        private RectTransform iconRow;
        private TMP_Text stepLabel, hintLabel, doneLabel, goalLabel;
        private Image panelImage;
        private Color panelColor;
        private readonly StringBuilder builder = new StringBuilder();
        private float animTime;
        private float celebrate;
        private bool showing;
        private bool pending;
        private bool laidOut;

        // Lo que mostrará el próximo Show (se aplaza mientras dura el "¡Bien hecho!").
        private TutorialStep nextStep;
        private IReadOnlyList<PlayerSlot> nextPlayers;
        private int nextNumber, nextCount;
        private string nextHint;

        public bool IsShowing => showing;
        public bool IsCelebrating => celebrate > 0f;
        public bool IsIdle { get; private set; }
        public string Title => title != null ? title.text : string.Empty;
        public string Body => body != null ? body.text : string.Empty;
        public string Buttons => buttons != null ? buttons.text : string.Empty;
        public string StepText => stepLabel != null ? stepLabel.text : string.Empty;
        public string HintText => hintLabel != null && hintLabel.gameObject.activeSelf ? hintLabel.text : string.Empty;
        public string GoalText => goalLabel != null ? goalLabel.text : string.Empty;
        public RectTransform Panel => panel;

        public void Configure(RectTransform cardPanel, CanvasGroup cardGroup, TMP_Text cardTitle, TMP_Text cardBody, TMP_Text cardButtons)
        {
            panel = cardPanel;
            group = cardGroup;
            title = cardTitle;
            body = cardBody;
            buttons = cardButtons;
            group.alpha = 0f;
            laidOut = false;
            LayOut();
        }

        private void Awake() => LayOut();

        // La escena guarda el cartel antiguo (centrado, 900×230); se recoloca al cargar sin reconstruir el nivel.
        private void LayOut()
        {
            if (laidOut || panel == null || title == null)
                return;
            laidOut = true;
            TutorialCardLayout.Panel(panel);
            panelImage = panel.GetComponent<Image>();
            if (panelImage != null)
                panelColor = panelImage.color;
            TutorialCardLayout.Row(title, -10f, 62f, 50f, 820f);
            TutorialCardLayout.Row(body, -72f, 44f, 32f);
            TutorialCardLayout.Row(buttons, -118f, 62f, 40f);
            stepLabel = TutorialCardLayout.Copy(body, panel, "Step", UiFactory.Gold, FontStyles.Bold);
            TutorialCardLayout.Row(stepLabel, -12f, 40f, 26f, 1120f);
            stepLabel.alignment = TextAlignmentOptions.Left;
            hintLabel = TutorialCardLayout.Copy(body, panel, "Hint", TutorialCardLayout.HintColor, FontStyles.Italic);
            TutorialCardLayout.Row(hintLabel, -184f, 36f, 26f);
            doneLabel = TutorialCardLayout.Copy(title, panel, "Done", TutorialCardLayout.DoneColor, FontStyles.Bold);
            TutorialCardLayout.Row(doneLabel, -60f, 100f, 80f);
            doneLabel.gameObject.SetActive(false);
            if (panel.parent != null)
            {
                goalLabel = TutorialCardLayout.Goal(body, panel.parent);
                goalLabel.text = Text(TutorialGuide.GOAL_KEY, "Meta: llega al final de la pista");
            }
        }

        public void Show(TutorialStep step, IReadOnlyList<PlayerSlot> players) => Show(step, players, 0, 0, null);

        // number/count = 0 oculta el contador; step null = paso final "Llega a la meta".
        public void Show(TutorialStep step, IReadOnlyList<PlayerSlot> players, int number, int count, string hintKey)
        {
            nextStep = step;
            nextPlayers = players;
            nextNumber = number;
            nextCount = count;
            nextHint = hintKey;
            pending = true;
            if (!IsCelebrating)
                Apply();
        }

        private void Apply()
        {
            pending = false;
            LayOut();
            var step = nextStep;
            var table = LocalizedText.Table;
            bool keyed = step != null && !string.IsNullOrEmpty(step.textKey) && table != null;
            if (step == null)
            {
                title.text = Text(TutorialGuide.FINAL_TITLE_KEY, "Llega a la meta");
                body.text = Text(TutorialGuide.FINAL_TEXT_KEY, "Sigue la corriente hasta el final de la pista.");
            }
            else
            {
                title.text = keyed ? table.Get(step.textKey + ".title") : step.title;
                body.text = keyed ? table.Get(step.textKey + ".text") : step.text;
            }
            if (stepLabel != null)
                stepLabel.text = nextCount > 0 && table != null ? table.Format(TutorialGuide.STEP_KEY, nextNumber, nextCount) : string.Empty;
            if (hintLabel != null)
            {
                hintLabel.gameObject.SetActive(!string.IsNullOrEmpty(nextHint));
                hintLabel.text = string.IsNullOrEmpty(nextHint) ? string.Empty : Text(nextHint, nextHint);
            }
            ShowButtons(step, nextPlayers);
            SetContentVisible(true);
            IsIdle = false;
            showing = true;
            animTime = 0f;
        }

        private static string Text(string key, string fallback)
        {
            var table = LocalizedText.Table;
            return table != null && table.Has(key) ? table.Get(key) : fallback;
        }

        private void ShowButtons(TutorialStep step, IReadOnlyList<PlayerSlot> players)
        {
            builder.Clear();
            if (step != null)
            {
                int shown = 0;
                for (int i = 0; players != null && i < players.Count; i++)
                {
                    var slot = players[i];
                    if (slot.IsBot)
                        continue;
                    if (shown++ > 0)
                        builder.Append("     ");
                    builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(slot.Color)).Append(">J").Append(slot.Index + 1).Append("</color> ");
                    builder.Append(InputGlyphs.Label(step.action, InputGlyphs.KindOf(slot.Input)));
                }
                if (shown == 0)
                    builder.Append(InputGlyphs.Label(step.action, InputDeviceKind.Xbox));
            }
            buttons.text = builder.ToString();
            ShowIcons(step, players);
        }

        // Los botones se muestran con los iconos Kenney de cada dispositivo (docs/07 §6); las teclas sin icono (W, flechas)
        // se dibujan como tecla de texto. El texto queda de respaldo (y de lectura para pruebas) y se apaga con iconos.
        private void ShowIcons(TutorialStep step, IReadOnlyList<PlayerSlot> players)
        {
            var set = InputIconSet.Instance;
            if (step == null || set == null || set.Count == 0)
            {
                buttons.enabled = step != null;
                if (iconRow != null)
                    iconRow.gameObject.SetActive(false);
                return;
            }

            EnsureRow();
            for (int i = iconRow.childCount - 1; i >= 0; i--)
                Destroy(iconRow.GetChild(i).gameObject);

            int shown = 0;
            for (int i = 0; players != null && i < players.Count; i++)
            {
                var slot = players[i];
                if (slot.IsBot)
                    continue;
                if (shown++ > 0)
                    AddLabel("   ", Color.white);
                AddLabel("J" + (slot.Index + 1), slot.Color);
                AddIcons(set, step.action, InputGlyphs.KindOf(slot.Input));
            }
            if (shown == 0)
                AddIcons(set, step.action, InputDeviceKind.Xbox);

            buttons.enabled = false;
            iconRow.gameObject.SetActive(true);
        }

        private void AddIcons(InputIconSet set, TutorialAction action, InputDeviceKind kind)
        {
            foreach (var token in InputGlyphs.Icons(action, kind))
            {
                var sprite = set.Get(token);
                string cap = sprite == null ? InputGlyphs.KeyCap(token) : null;
                if (sprite != null)
                    AddIcon(sprite);
                else if (cap != null)
                    TutorialCardLayout.KeyCap(buttons, iconRow, cap, ICON_SIZE);
                else
                    AddLabel(token == "+" || token == "/" ? " " + token + " " : token, Color.white);
            }
        }

        private void EnsureRow()
        {
            if (iconRow != null)
                return;
            var go = new GameObject("Icons", typeof(RectTransform));
            iconRow = (RectTransform)go.transform;
            iconRow.SetParent(buttons.transform.parent, false);
            var source = buttons.rectTransform;
            iconRow.anchorMin = source.anchorMin;
            iconRow.anchorMax = source.anchorMax;
            iconRow.pivot = new Vector2(0.5f, 0.5f);
            iconRow.anchoredPosition = source.anchoredPosition - new Vector2(0f, (source.pivot.y - 0.5f) * source.sizeDelta.y);
            iconRow.sizeDelta = new Vector2(source.sizeDelta.x, ICON_SIZE + 6f);
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 10f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private void AddIcon(Sprite sprite)
        {
            var go = new GameObject(sprite.name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(iconRow, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            float aspect = sprite.rect.width / Mathf.Max(sprite.rect.height, 1f);
            ((RectTransform)go.transform).sizeDelta = new Vector2(ICON_SIZE * aspect, ICON_SIZE);
        }

        private void AddLabel(string text, Color color)
        {
            var label = Instantiate(buttons, iconRow);
            label.enabled = true;
            label.text = text;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = false;
            label.ForceMeshUpdate();
            label.rectTransform.sizeDelta = new Vector2(label.preferredWidth + 4f, ICON_SIZE);
        }

        // Paso cumplido: "¡Bien hecho!" en verde; el siguiente Show espera a que termine.
        public void Celebrate()
        {
            LayOut();
            celebrate = TutorialGuide.CELEBRATE_SECONDS;
            showing = true;
            animTime = 0f;
            IsIdle = false;
            if (doneLabel != null)
                doneLabel.text = Text(TutorialGuide.DONE_KEY, "¡Bien hecho!");
            SetContentVisible(false);
        }

        public void SetIdle(bool idle) => IsIdle = idle && showing && !IsCelebrating;

        public void Hide()
        {
            pending = false;
            if (!showing)
                return;
            showing = false;
            animTime = 0f;
        }

        private void SetContentVisible(bool visible)
        {
            title.gameObject.SetActive(visible);
            body.gameObject.SetActive(visible);
            if (iconRow != null)
                iconRow.gameObject.SetActive(visible && !buttons.enabled);
            buttons.gameObject.SetActive(visible);
            if (stepLabel != null)
                stepLabel.gameObject.SetActive(visible);
            if (hintLabel != null)
                hintLabel.gameObject.SetActive(visible && !string.IsNullOrEmpty(hintLabel.text));
            if (doneLabel != null)
                doneLabel.gameObject.SetActive(!visible);
        }

        private void Update()
        {
            if (group == null)
                return;
            float dt = Time.unscaledDeltaTime;
            animTime += dt;
            if (celebrate > 0f)
            {
                celebrate -= dt;
                if (celebrate <= 0f)
                {
                    celebrate = 0f;
                    if (pending)
                        Apply();
                    else
                    {
                        SetContentVisible(true);
                        showing = false;
                        animTime = 0f;
                    }
                }
            }
            if (showing)
            {
                float t = Mathf.Clamp01(animTime / IN_TIME);
                float scale = t < 0.7f ? Mathf.Lerp(0f, 1.2f, t / 0.7f) : Mathf.Lerp(1.2f, 1f, (t - 0.7f) / 0.3f);
                panel.localScale = Vector3.one * scale;
                group.alpha = 1f;
                Animate();
            }
            else
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, dt / OUT_TIME);
            }
        }

        // La tecla late siempre un poco; inactivo, rebota más y el cartel parpadea en dorado.
        private void Animate()
        {
            float time = Time.unscaledTime;
            if (iconRow != null)
            {
                float pulse = IsIdle ? 1f + 0.2f * Mathf.Abs(Mathf.Sin(time * 6f)) : 1f + 0.06f * Mathf.Sin(time * 4f);
                iconRow.localScale = Vector3.one * pulse;
            }
            if (panelImage == null)
                return;
            if (IsCelebrating)
                panelImage.color = Color.Lerp(panelColor, new Color(0.08f, 0.45f, 0.18f, 0.92f), 0.85f);
            else if (IsIdle)
                panelImage.color = Color.Lerp(panelColor, new Color(0.55f, 0.42f, 0.05f, 0.95f), 0.5f + 0.5f * Mathf.Sin(time * 8f));
            else
                panelImage.color = panelColor;
        }
    }
}
