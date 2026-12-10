using UnityEngine;

namespace GasSafari.Core
{
    // Capas físicas de docs/10 §11, resueltas una sola vez.
    public static class GameLayers
    {
        public static readonly int Raft = LayerMask.NameToLayer("Raft");
        public static readonly int Character = LayerMask.NameToLayer("Character");
        public static readonly int CharacterInWater = LayerMask.NameToLayer("CharacterInWater");
        public static readonly int Environment = LayerMask.NameToLayer("Environment");
        public static readonly int Hazard = LayerMask.NameToLayer("Hazard");
        public static readonly int Trigger = LayerMask.NameToLayer("Trigger");
        public static readonly int PowerUp = LayerMask.NameToLayer("PowerUp");
        public static readonly int Water = LayerMask.NameToLayer("Water");
        public static readonly int Ghost = LayerMask.NameToLayer("Ghost");
        // PV-86: cierre invisible de los jefes de Historia. Solo choca con la balsa y los animales (ni paredes, ni pistones,
        // ni cajas ni peligros). Si la capa no existe (proyecto sin ProjectSetup), se usa Environment.
        public static readonly int BossRaw = LayerMask.NameToLayer("Boss");
        public static int Boss => BossRaw >= 0 ? BossRaw : Environment;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SetupBossCollisions()
        {
            if (BossRaw < 0)
                return;
            for (int layer = 0; layer < 32; layer++)
            {
                bool collide = layer == Raft || layer == Character || layer == CharacterInWater;
                Physics.IgnoreLayerCollision(BossRaw, layer, !collide);
            }
        }

        public static readonly int WaterMask = 1 << Water;

        // Pantalla dividida de Carrera por Equipos: capa de la cámara virtual de cada mitad (sin objetos que se dibujen).
        public const string TEAM_CAMERA_A = "TeamCamA";
        public const string TEAM_CAMERA_B = "TeamCamB";
    }
}
