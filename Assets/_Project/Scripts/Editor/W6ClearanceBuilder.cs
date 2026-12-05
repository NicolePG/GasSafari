using System.Linq;
using GasSafari.Core;
using GasSafari.Hazards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GasSafari.Editor
{
    internal static class W6ClearanceBuilder
    {
        private const string Directory = "Assets/_Project/Scenes/Juego/Niveles/";
        private const string GateScene = Directory + "N26_W6-1_FiestaEspejo.unity";
        private const string WallScene = Directory + "N30_W6-5_CoronaRey.unity";
        private const string GateBumper = "DefensaCompuerta";
        private const string WallBumper = "DefensaPuertoOeste";

        [MenuItem("Gas Safari/QA/Aplicar defensas W6 (M9-09)")]
        private static void UpdateExistingScenes()
        {
            ApplyToScene(GateScene, scene =>
            {
                var gate = Components<TimedGate>(scene).Single(item => Mathf.Abs(item.transform.position.z - 100f) < 2f);
                ProtectGate(gate);
            });
            ApplyToScene(WallScene, ProtectHarborWall);
        }

        private static void ApplyToScene(string path, System.Action<Scene> apply)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.isLoaded;
            if (!alreadyOpen)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                apply(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (!alreadyOpen)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static T[] Components<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        internal static void ProtectGate(TimedGate gate)
        {
            var state = new SerializedObject(gate);
            var leaf = (BoxCollider)state.FindProperty("doorCollider").objectReferenceValue;
            var door = leaf.transform;
            var model = door.GetComponentInChildren<MeshRenderer>();
            var bumper = Cube(GateBumper, door, door.gameObject.layer, model != null ? model.sharedMaterial : null);
            var scale = door.lossyScale;
            // La defensa toca el casco antes de que la nariz o el cuello alcancen la hoja.
            // Medidas y altura libre: decisión provisional, pendiente de playtest.
            float height = 0.55f / scale.y;
            bumper.localPosition = leaf.center + Vector3.down * (leaf.size.y * 0.5f - height * 0.5f);
            bumper.localScale = new Vector3(leaf.size.x, height, leaf.size.z + 1.6f / scale.z);
            state.FindProperty("openHeight").floatValue = 4.6f;
            state.FindProperty("minimumOpeningHeight").floatValue = 3.7f;
            state.FindProperty("crewBumper").objectReferenceValue = bumper.GetComponent<BoxCollider>();
            state.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void ProtectHarborWall(Scene scene)
        {
            var walls = Components<BounceWall>(scene).Single(item => item.name == "Walls").transform;
            var left = walls.GetComponentsInChildren<BoxCollider>().Where(wall => wall.name == "Wall" && wall.transform.position.x < 0f)
                .OrderBy(wall => Mathf.Abs(wall.transform.position.z - 97f)).First();
            var bumper = Cube(WallBumper, walls, GameLayers.Environment, left.GetComponent<MeshRenderer>().sharedMaterial);
            // Labio sumergido contra el casco en ambos sentidos del tramo del contacto (z ≈ 97).
            // El interior libre queda a 0,7 m de la pared. Decisión provisional, pendiente de playtest.
            float innerEdge = left.bounds.max.x;
            bumper.position = new Vector3(innerEdge + 0.32f, -0.05f, 97f);
            bumper.rotation = Quaternion.identity;
            bumper.localScale = new Vector3(0.76f, 1.1f, 24f);
        }

        private static Transform Cube(string name, Transform parent, int layer, Material material)
        {
            var piece = parent.Find(name);
            if (piece == null)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = name;
                piece = cube.transform;
                piece.SetParent(parent, false);
            }
            piece.gameObject.layer = layer;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            return piece;
        }
    }
}
