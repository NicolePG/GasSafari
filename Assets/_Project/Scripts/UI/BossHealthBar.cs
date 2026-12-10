using GasSafari.Hazards;
using GasSafari.Level;
using TMPro;
using UnityEngine;

namespace GasSafari.UI
{
    // Barra grande del jefe de Historia (PV-86): arriba al centro, bajo el cronómetro y el medidor de equipo, con su
    // nombre. La franja fina de abajo es el tiempo que le queda antes de rendirse (anti-atasco de 90 s).
    internal sealed class BossHealthBar : MonoBehaviour
    {
        private static readonly Color Back = new Color(0.06f, 0.08f, 0.13f, 0.92f);
        private static readonly Color Lost = new Color(1f, 0.93f, 0.8f, 0.9f);
        private static readonly Color Timer = new Color(0.62f, 0.66f, 0.78f, 0.85f);

        private StoryBossEncounter boss;
        private CanvasGroup group;
        private RectTransform fill;
        private RectTransform trail;
        private RectTransform timer;
        private UnityEngine.UI.Image fillImage;
        private Color baseColor;
        private float shown = 1f;
        private float trailValue = 1f;
        private float flash;
        private int lastHits;
        private LocalizedText reminder;
        private string reminderShown;
        private float reminderIn;
        private bool octopus;

        internal static BossHealthBar Create(Transform parent, StoryBossEncounter encounter)
        {
            var root = UiFactory.Rect("StoryBossBar", parent);
            UiFactory.Place(root, new Vector2(0.5f, 1f), new Vector2(760f, 70f), new Vector2(0f, -224f));
            var bar = root.gameObject.AddComponent<BossHealthBar>();
            bar.boss = encounter;
            bar.Build(root, encounter.State.Kind);
            return bar;
        }

        private void Build(RectTransform root, StoryBossKind kind)
        {
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            octopus = kind == StoryBossKind.Octopus;
            baseColor = octopus ? new Color(0.95f, 0.52f, 0.18f) : new Color(0.78f, 0.1f, 0.16f);

            var name = UiFactory.Label(root, "Name", octopus ? "boss.octopus.name" : "boss.dragon.name", 27f,
                TextAlignmentOptions.Bottom, UiFactory.Cream, FontStyles.Bold).Outlined();
            UiFactory.Region(name.Label.rectTransform, new Vector2(0f, 0.52f), Vector2.one);
            name.Label.enableWordWrapping = false;

            var frame = Picture(root, "Frame", Back);
            UiFactory.Region(frame, Vector2.zero, new Vector2(1f, 0.52f));
            var inner = UiFactory.Rect("Inner", frame);
            UiFactory.Region(inner, Vector2.zero, Vector2.one, new Vector4(5f, 10f, 5f, 5f));
            UiFactory.Stretch(Picture(inner, "Empty", new Color(0.2f, 0.22f, 0.28f)));
            trail = Picture(inner, "Lost", Lost);
            UiFactory.Region(trail, Vector2.zero, Vector2.up);
            fill = Picture(inner, "Health", baseColor);
            fillImage = fill.GetComponent<UnityEngine.UI.Image>();
            UiFactory.Region(fill, Vector2.zero, Vector2.up);
            for (int i = 1; i < 4; i++)
            {
                var notch = Picture(inner, "Notch", Back);
                UiFactory.Place(notch, new Vector2(i / 4f, 0.5f), new Vector2(2f, 22f), Vector2.zero);
                notch.pivot = new Vector2(0.5f, 0.5f);
            }
            timer = Picture(frame, "GiveUp", Timer);
            UiFactory.Region(timer, Vector2.zero, Vector2.zero, new Vector4(5f, 3f, 0f, -6f));
            timer.anchorMax = new Vector2(1f, 0f);

            // Recordatorio fijo de cómo dañarlo, en una línea pequeña bajo la barra (no tapa la balsa).
            reminder = UiFactory.Label(root, "Reminder", null, 20f, TextAlignmentOptions.Top, UiFactory.Gold).Outlined();
            UiFactory.Region(reminder.Label.rectTransform, new Vector2(0f, -0.55f), new Vector2(1f, -0.04f));
            reminder.Label.enableWordWrapping = false;
        }

        // Texto del recordatorio con las teclas reales de los jugadores locales (y la munición del pulpo).
        internal string ReminderText => reminderShown;

        private void UpdateReminder()
        {
            reminderIn -= Time.unscaledDeltaTime;
            if (reminderIn > 0f)
                return;
            reminderIn = 0.25f;
            var table = LocalizedText.Table;
            string text = octopus
                ? table.Format("boss.octopus.reminder", boss.State.Ammo, GameplayControlHints.LocalBindings("Ability"))
                : table.Format("boss.dragon.reminder", GameplayControlHints.LocalBindings("Fart"));
            if (text == reminderShown)
                return;
            reminderShown = text;
            reminder.SetLiteral(text);
        }

        private static RectTransform Picture(Transform parent, string name, Color color) =>
            UiFactory.Picture(parent, name, (Sprite)null, color, false).rectTransform;

        private void LateUpdate()
        {
            if (boss == null)
            {
                group.alpha = 0f;
                return;
            }
            var state = boss.State;
            bool visible = state.IsVisible && state.Phase != BossPhase.Retreating;
            float targetAlpha = visible ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.unscaledDeltaTime * (visible ? 3f : 1.2f));
            if (group.alpha <= 0f)
                return;
            UpdateReminder();

            float value = state.MaxHealth > 0f ? Mathf.Clamp01(state.Health / state.MaxHealth) : 0f;
            if (state.Phase == BossPhase.Entering)
                value = Mathf.Clamp01(state.PhaseTime / 1.2f);
            if (state.Hits != lastHits)
            {
                lastHits = state.Hits;
                flash = 1f;
            }
            shown = Mathf.MoveTowards(shown, value, Time.unscaledDeltaTime * 2.5f);
            trailValue = trailValue < shown ? shown : Mathf.MoveTowards(trailValue, shown, Time.unscaledDeltaTime * 0.6f);
            fill.anchorMax = new Vector2(shown, 1f);
            trail.anchorMax = new Vector2(trailValue, 1f);
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 4f);
            fillImage.color = Color.Lerp(baseColor, Color.white, flash * 0.8f);

            float left = 1f;
            if (state.Phase == BossPhase.Fighting && boss.GiveUpTime > 0f)
                left = Mathf.Clamp01(1f - state.PhaseTime / boss.GiveUpTime);
            else if (state.Phase == BossPhase.Defeated)
                left = 0f;
            timer.anchorMax = new Vector2(left, 0f);
        }
    }
}
