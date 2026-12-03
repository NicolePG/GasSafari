using System;
using UnityEngine;

namespace GasSafari.VFX
{
    // Prefabs de efectos y cuántos precalentar en el pool.
    [CreateAssetMenu(menuName = "Gas Safari/VFX Library", fileName = "VfxLibrary")]
    public class VfxLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public VfxId id;
            public PooledVfx prefab;
            public int prewarm;
        }

        public Entry[] entries;

        [Header("Impactos de la balsa")]
        [SerializeField, Min(0)] private float impactSpeed = 6f;
        [SerializeField, Min(0)] private float impactShake = 0.6f;
        [SerializeField, Min(0)] private float impactInterval = 0.35f;

        [Header("Ráfaga")]
        [SerializeField, Range(0, 12)] private int blastStartParticles = 8;
        [SerializeField, Range(0, 12)] private int blastEndParticles = 6;

        [Header("Súper Pedo")]
        [SerializeField] private Color superFlash = new Color(1f, 0.76f, 0.32f, 0.18f);
        [SerializeField, Min(0)] private float superFlashSeconds = 0.24f;

        [Header("Interfaz")]
        [SerializeField, Range(1f, 1.2f)] private float focusPeak = 1.12f;
        [SerializeField, Min(0)] private float focusBounceSeconds = 0.18f;
        [SerializeField] private Color starGlow = new Color(1f, 0.75f, 0.2f, 0.5f);
        [SerializeField, Range(1f, 2f)] private float starGlowScale = 1.45f;
        [SerializeField, Min(0)] private float starGlowSeconds = 0.35f;

        public float ImpactSpeed => impactSpeed;
        public float ImpactShake => impactShake;
        public float ImpactInterval => impactInterval;
        public int BlastStartParticles => blastStartParticles;
        public int BlastEndParticles => blastEndParticles;
        public Color SuperFlash => superFlash;
        public float SuperFlashSeconds => superFlashSeconds;
        public float FocusPeak => focusPeak;
        public float FocusBounceSeconds => focusBounceSeconds;
        public Color StarGlow => starGlow;
        public float StarGlowScale => starGlowScale;
        public float StarGlowSeconds => starGlowSeconds;
    }
}
