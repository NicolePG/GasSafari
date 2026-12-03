using GasSafari.Core;
using GasSafari.Progression;
using GasSafari.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace GasSafari.UI
{
    internal sealed class SuperFartFlash : MonoBehaviour
    {
        private static SuperFartFlash activeHud;
        private VfxLibrary settings;
        private Image overlay;
        private float until;

        private void Awake()
        {
            settings = Services.Vfx?.Library;
            overlay = UiFactory.Picture(transform, "SuperFartFlash", (Sprite)null, Color.clear, false);
            UiFactory.Stretch(overlay.rectTransform).SetAsFirstSibling();
            overlay.enabled = false;
        }

        private void OnEnable()
        {
            activeHud = this;
            GameEvents.OnSuperFart += OnSuperFart;
        }

        private void OnDisable()
        {
            GameEvents.OnSuperFart -= OnSuperFart;
            if (activeHud == this)
                activeHud = null;
            overlay.enabled = false;
        }

        internal static void ShowReplica()
        {
            if (activeHud != null)
                activeHud.Show();
        }

        private void OnSuperFart(float power) => Show();

        private void Show()
        {
            if (settings == null || GameSettings.ReduceFlashes || settings.SuperFlashSeconds <= 0f)
                return;
            until = Time.unscaledTime + settings.SuperFlashSeconds;
            overlay.color = settings.SuperFlash;
            overlay.enabled = true;
        }

        private void LateUpdate()
        {
            if (!overlay.enabled)
                return;
            float remaining = until - Time.unscaledTime;
            if (remaining <= 0f || GameSettings.ReduceFlashes)
            {
                overlay.enabled = false;
                return;
            }
            var tint = settings.SuperFlash;
            tint.a *= remaining / settings.SuperFlashSeconds;
            overlay.color = tint;
        }
    }
}
