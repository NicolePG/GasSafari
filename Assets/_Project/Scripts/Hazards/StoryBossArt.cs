using UnityEngine;

namespace GasSafari.Hazards
{
    // Materiales toon y de aviso de los jefes de Historia (PV-86). Lo crea «Gas Safari/Setup/Crear arte de jefes de Historia»
    // en Resources para que el build incluya los shaders.
    [CreateAssetMenu(menuName = "Gas Safari/Story Boss Art", fileName = "StoryBossArt")]
    public sealed class StoryBossArt : ScriptableObject
    {
        internal const string ResourcePath = "StoryBossArt";

        [Header("Pulpo")]
        public Material octopusSkin;
        public Material octopusSpots;
        public Material octopusSuckers;
        public Material octopusEyes;
        public Material octopusBrow;
        [Header("Dragón")]
        public Material dragonScales;
        public Material dragonCrimson;
        public Material dragonHorn;
        public Material dragonEyes;
        public Material dragonMembrane;
        [Header("Avisos y disparos")]
        public Material telegraph;
        public Material shadow;
        public Material fartShot;
        public Material fireball;
        public Material splash;
        public Material pickupGlow;
        [Tooltip("Modelo del mango P03: munición del pulpo")] public GameObject mango;

        private static StoryBossArt cached;

        internal static StoryBossArt Load()
        {
            if (cached == null)
                cached = Resources.Load<StoryBossArt>(ResourcePath);
            return cached;
        }
    }
}
