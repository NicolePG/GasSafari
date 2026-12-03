using System.Collections.Generic;
using GasSafari.Hazards;
using GasSafari.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GasSafari.Editor
{
    // M9-09: cuenta los peligros (HazardBase) de cada nivel para elegir dónde revisar el clipping fuera de los recorridos.
    public static class HazardCensus
    {
        [MenuItem("Gas Safari/QA/Contar peligros por nivel (M9-09)")]
        private static void Count()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var catalog = GameCatalog.Instance;
            var levels = new List<GasSafari.Level.LevelData> { catalog.tutorial };
            foreach (var world in catalog.worlds)
                levels.AddRange(world.levels);
            var counts = new List<string>();
            foreach (var level in levels)
            {
                var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Juego/Niveles/{level.sceneName}.unity");
                int hazards = 0;
                foreach (var root in scene.GetRootGameObjects())
                    hazards += root.GetComponentsInChildren<HazardBase>(true).Length;
                counts.Add($"{hazards:D3} {level.id} {level.sceneName}");
            }
            counts.Sort();
            counts.Reverse();
            Debug.Log("M9-09 peligros por nivel: " + string.Join(" | ", counts));
        }
    }
}
