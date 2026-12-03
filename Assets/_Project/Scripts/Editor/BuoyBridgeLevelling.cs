using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GasSafari.Editor
{
    // M9-09: la franja de agua del puente de ayuda (H22) sobresale del hueco por cada lado con la pendiente del cauce. En W5-5
    // (21°) esos 3 m del extremo bajo quedaban hasta 1,1 m por debajo del agua del tramo de llegada: la balsa resbalaba bajo esa
    // superficie y volvía al checkpoint. El solape se acorta hasta que la franja no se separe más de MaxStep de la orilla.
    // Valores: decisión provisional, pendiente de playtest.
    public static class BuoyBridgeLevelling
    {
        public const float Overlap = 3f;
        public const float MinOverlap = 0.5f;
        public const float MaxStep = 0.2f;
        private static readonly string[] Scenes =
        {
            "N18_W4-3_GeiseresVapor", "N22_W5-2_RampasAbismo", "N25_W5-5_MegatoboganJefe", "N30_W6-5_CoronaRey"
        };

        // Solape a cada lado del hueco para una franja con esta inclinación.
        public static float OverlapFor(Vector3 forward)
        {
            float slope = Mathf.Abs(forward.y) / Mathf.Max(0.01f, new Vector2(forward.x, forward.z).magnitude);
            return slope < 1e-3f ? Overlap : Mathf.Clamp(MaxStep / slope, MinOverlap, Overlap);
        }

        [MenuItem("Gas Safari/QA/Puentes de boyas: ajustar solapes (M9-09)")]
        private static void Apply()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            foreach (string name in Scenes)
            {
                var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Juego/Niveles/{name}.unity");
                int index = 0;
                bool changed = false;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var bridge in root.GetComponentsInChildren<Transform>(true))
                        if (bridge.name == "PuenteBoyas")
                            changed |= Trim(name, index++, bridge);
                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
        }

        private static bool Trim(string scene, int index, Transform bridge)
        {
            var water = bridge.Find("Agua");
            if (water == null)
                return false;
            // Las hileras de boyas llegan 2 m más allá de cada borde del hueco y no cambian: sirven de medida.
            float buoyEnd = 0f;
            foreach (Transform child in bridge)
                if (child.name == "Boya")
                    buoyEnd = Mathf.Max(buoyEnd, Mathf.Abs(child.localPosition.z));
            if (buoyEnd <= 2f)
                return false;
            float gap = 2f * (buoyEnd - 2f);
            float overlap = OverlapFor(bridge.forward);
            float current = (water.localScale.z - gap) * 0.5f;
            float pitch = Mathf.Asin(Mathf.Clamp(-bridge.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            Debug.Log($"M9-09 puente {scene}#{index}: hueco {gap:F2} m, inclinación {pitch:F1}°, solape {current:F2} → {overlap:F2} m");
            if (Mathf.Abs(current - overlap) < 0.01f)
                return false;
            var scale = water.localScale;
            scale.z = gap + 2f * overlap;
            water.localScale = scale;
            EditorUtility.SetDirty(water);
            return true;
        }
    }
}
