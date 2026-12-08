using GasSafari.Level;
using TMPro;
using UnityEngine;

namespace GasSafari.UI
{
    // PV-83: al empezar un nivel, cartel de 2–3 s con el nombre y su mecánica en una línea; entra desde arriba y se desvanece.
    // No sale en el tutorial (tiene su propia tarjeta arriba) ni en el río Infinito.
    public sealed class LevelIntroBanner : MonoBehaviour
    {
        public const float DURATION = 2.8f;
        private const float ENTER = 0.35f;
        private const float FADE = 0.4f;
        private const float DROP = 90f;
        private static readonly Vector2 Target = new Vector2(0f, -222f);

        private RectTransform panel;
        private CanvasGroup group;
        private float age;

        public static bool ShowsFor(LevelData data) =>
            data != null && !string.IsNullOrEmpty(data.id) && !data.id.StartsWith("T") && !EndlessLauncher.IsEndlessLevel(data) &&
            LocalizedText.Table != null && LocalizedText.Table.Has(data.NameKey) && LocalizedText.Table.Has(data.MechanicKey);

        public static LevelIntroBanner Show(Transform parent, LevelData data)
        {
            if (!ShowsFor(data))
                return null;
            var banner = new GameObject(nameof(LevelIntroBanner), typeof(RectTransform)).AddComponent<LevelIntroBanner>();
            banner.transform.SetParent(parent, false);
            UiFactory.Stretch((RectTransform)banner.transform);
            banner.Build(data);
            return banner;
        }

        private void Build(LevelData data)
        {
            var background = UiFactory.Picture(transform, "Panel", (Sprite)null, new Color(0.06f, 0.1f, 0.15f, 0.88f));
            panel = background.rectTransform;
            UiFactory.Place(panel, new Vector2(0.5f, 1f), new Vector2(1100f, 130f), Target + new Vector2(0f, DROP));
            group = background.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            background.raycastTarget = false;
            var title = UiFactory.Label(panel, "Name", data.NameKey, 50f, color: UiFactory.Gold, style: FontStyles.Bold).Outlined();
            UiFactory.Region(title.Label.rectTransform, new Vector2(0f, 0.45f), Vector2.one, new Vector4(20f, 20f, 6f, 4f));
            var line = UiFactory.Label(panel, "Objective", data.MechanicKey, 30f, color: UiFactory.Cream);
            UiFactory.Region(line.Label.rectTransform, Vector2.zero, new Vector2(1f, 0.45f), new Vector4(20f, 20f, 4f, 10f));
            Apply();
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= DURATION)
            {
                Destroy(gameObject);
                return;
            }
            Apply();
        }

        private void Apply()
        {
            float enter = Mathf.Clamp01(age / ENTER);
            float ease = 1f - (1f - enter) * (1f - enter);
            panel.anchoredPosition = Target + new Vector2(0f, DROP * (1f - ease));
            panel.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, ease);
            group.alpha = Mathf.Min(ease, Mathf.Clamp01((DURATION - age) / FADE));
        }
    }
}
