using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GasSafari.UI
{
    // Coloca el cartel del tutorial como franja superior (PV-83): no tapa la balsa, los avatares ni el "¡SYNC!" del centro.
    // Las medidas son de la referencia 1920×1080; el canvas escala por ancho, así que en 16:10 queda igual de arriba.
    internal static class TutorialCardLayout
    {
        public const float PANEL_TOP = -62f;
        public static readonly Vector2 PanelSize = new Vector2(1180f, 226f);
        public static readonly Color GoalColor = new Color(0.04f, 0.1f, 0.2f, 0.82f);
        public static readonly Color HintColor = new Color(0.78f, 0.93f, 1f, 1f);
        public static readonly Color DoneColor = new Color(0.36f, 0.95f, 0.45f, 1f);

        public static void Panel(RectTransform panel)
        {
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
            panel.pivot = new Vector2(0.5f, 1f);
            panel.anchoredPosition = new Vector2(0f, PANEL_TOP);
            panel.sizeDelta = PanelSize;
        }

        // Fila dentro del cartel, centrada y medida desde su borde superior.
        public static void Row(TMP_Text text, float top, float height, float size, float width = 1120f)
        {
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, top);
            rect.sizeDelta = new Vector2(width, height);
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 0.6f;
            text.fontSizeMax = size;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        public static TMP_Text Copy(TMP_Text template, Transform parent, string name, Color color, FontStyles style)
        {
            var text = Object.Instantiate(template, parent);
            text.name = name;
            text.enabled = true;
            text.text = string.Empty;
            text.color = color;
            text.fontStyle = style;
            text.raycastTarget = false;
            return text;
        }

        // Banner fijo "Meta: …" encima del cartel; sigue visible entre pasos.
        public static TMP_Text Goal(TMP_Text template, Transform canvas)
        {
            var back = new GameObject("Goal", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)back.transform;
            rect.SetParent(canvas, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -10f);
            rect.sizeDelta = new Vector2(820f, 46f);
            var image = back.GetComponent<Image>();
            image.color = GoalColor;
            image.raycastTarget = false;
            var text = Copy(template, rect, "GoalText", UiFactory.Gold, FontStyles.Bold);
            Row(text, -4f, 38f, 28f, 800f);
            return text;
        }

        // Tecla de texto (W, ↑…) con fondo claro, para las teclas sin icono Kenney.
        public static RectTransform KeyCap(TMP_Text template, Transform row, string label, float size)
        {
            var go = new GameObject("Key_" + label, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(row, false);
            rect.sizeDelta = new Vector2(size, size);
            var image = go.GetComponent<Image>();
            image.color = UiFactory.Cream;
            image.raycastTarget = false;
            var text = Copy(template, rect, "Label", UiFactory.Ink, FontStyles.Bold);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            text.fontSize = size * 0.62f;
            text.enableAutoSizing = false;
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            return rect;
        }
    }
}
