using System.Collections.Generic;
using System.Linq;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GasSafari.Editor
{
    // PV-86 TAREA 5: busca, en todos los niveles y en las escenas de modos (Fiesta e Infinito), mallas grandes y sólidas
    // (puentes, arcos, muros, pilares, toldos, rocas) que meten geometría en el cauce a la altura de la balsa y que no
    // tienen un collider sólido en una capa que choque con la balsa. El informe da el hueco libre sobre el agua.
    // «Corregir» actúa solo sobre las piezas de Fixable (revisadas una a una): les pone un MeshCollider no convexo (forma
    // exacta: se sigue pasando por debajo del arco) en la capa Environment. El resto del informe es por diseño (barreras
    // de burbujas y boyas de lección del tutorial, carteles de orilla, piezas con el collider del greybox al lado) o
    // queda anotado como pendiente de playtest en docs/15.
    public static class SolidMeshAudit
    {
        // Tamaño mínimo para contar como pieza grande, y grosor mínimo (los planos finos son decoración: carteles, calcos).
        private const float MinSize = 2.2f;
        private const float MinThickness = 0.25f;
        private const float MaxSize = 70f;
        // Franja de alturas sobre el agua donde la balsa o sus animales pueden chocar.
        private const float ReachBelow = -0.6f;
        private const float ReachAbove = 3.2f;

        private static readonly string[] ModeScenes =
        {
            "Fiesta/BalsaChocona", "Fiesta/BalsaGol", "Fiesta/CarreraBurbujas", "Fiesta/CocoCaliente", "Fiesta/PescaMangos",
            "Fiesta/RelevoPedos", "Fiesta/ReyBalsa", "Fiesta/TiroCoco", "Infinito/Infinito",
        };

        // Decoración sin choque por diseño: agua, suelo, orillas, cielo y fondos lejanos.
        private static readonly string[] Decoration =
        {
            "Ground", "Banks", "Acera", "Sky", "Backdrop", "Decor", "Mangos", "PowerUps", "VisualPass", "Art", "Tutorial",
        };

        public static IEnumerable<string> AllScenes()
        {
            foreach (var name in CollisionAudit.Scenes)
                yield return $"Assets/_Project/Scenes/Juego/Niveles/{name}.unity";
            foreach (var name in ModeScenes)
                yield return $"Assets/_Project/Scenes/Juego/{name}.unity";
        }

        [MenuItem("Gas Safari/QA/Auditar mallas sólidas sin collider (niveles y modos)")]
        public static void AuditMenu() => Run(false);

        [MenuItem("Gas Safari/QA/Corregir puentes sin collider (PV-86)")]
        public static void FixMenu() => Run(true);

        // Tableros de puente de W1-3 (Puente_N; sus pilares Puente_N_Pilar ya eran sólidos): la balsa los atravesaba.
        public static bool Fixable(Finding item) => item.WrongLayer != null ||
            item.Renderer.name.StartsWith("Puente_") && !item.Renderer.name.EndsWith("_Pilar");

        private static void Run(bool fix)
        {
            string previous = SceneManager.GetActiveScene().path;
            int total = 0, fixedCount = 0;
            foreach (var path in AllScenes())
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var found = Audit(scene);
                total += found.Count;
                int fixedHere = 0;
                foreach (var item in found)
                {
                    Debug.Log($"SOLIDAUDIT {scene.name} {item.Describe()}");
                    if (fix && Fixable(item))
                    {
                        item.Fix();
                        fixedHere++;
                    }
                }
                fixedCount += fixedHere;
                if (fixedHere > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            Debug.Log($"SOLIDAUDIT total={total} corregidas={fixedCount}");
            if (!string.IsNullOrEmpty(previous))
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }

        // Hueco libre bajo los puentes de W1-3: rayos hacia arriba desde el agua en todo el ancho del cauce.
        [MenuItem("Gas Safari/QA/Medir hueco bajo puentes W1-3 (PV-86)")]
        public static void MeasureBridgesMenu()
        {
            string previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Juego/Niveles/N03_W1-3_RioCiudad.unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var flow = Object.FindFirstObjectByType<FlowSpline>(FindObjectsInactive.Include);
            if (flow.SampleCount == 0)
                flow.Bake();
            foreach (var bridge in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            {
                if (!bridge.name.StartsWith("Puente_") || bridge.name.EndsWith("_Pilar"))
                    continue;
                int hint = 0;
                var center = flow.GetPointAhead(bridge.bounds.center, ref hint, 0f);
                flow.GetFlow(center, ref hint, out var forward, out _);
                var right = Vector3.Cross(Vector3.up, forward).normalized;
                var line = new System.Text.StringBuilder($"PV86HUECO {bridge.name} ancho={flow.Width:F1} agua={center.y:F2} pos={bridge.transform.position} :");
                for (float lane = -1f; lane <= 1.01f; lane += 0.125f)
                {
                    float lowest = 99f;
                    for (float along = -7f; along <= 7f; along += 0.5f)
                    {
                        var from = center + right * (lane * flow.Width * 0.5f) + forward * along + Vector3.down * 6f;
                        if (bridge.Raycast(new Ray(from, Vector3.up), out var hit, 30f))
                            lowest = Mathf.Min(lowest, hit.point.y - center.y);
                    }
                    line.Append($" {lane * flow.Width * 0.5f:+0.0;-0.0;0}:{lowest:F2}");
                }
                Debug.Log(line.ToString());
            }
            if (!string.IsNullOrEmpty(previous))
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }

        // Altura del pivote del modelo W1_Bridge sobre el agua: el arco deja ~4,8 m libres en el centro y ~3,8 m a 5 m del
        // eje (Melman sentado mide ~3 m); los estribos de las orillas siguen metidos en el agua. Decisión provisional,
        // pendiente de playtest. W1LevelsBuilder.Bridge usa el mismo valor.
        public const float BridgeLift = 1f;

        // PV-86: los tableros de W1-3 estaban girados 90° (el vano del modelo va en su eje X; el constructor sumaba 90°) y
        // quedaban a lo largo del cauce, a 0,6 m del agua: la balsa los atravesaba. Los cruza de orilla a orilla y los sube
        // a BridgeLift sobre el agua. Sus pilares no se tocan.
        [MenuItem("Gas Safari/QA/Corregir orientación y altura de puentes W1-3 (PV-86)")]
        public static void FixBridgesMenu()
        {
            string previous = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Juego/Niveles/N03_W1-3_RioCiudad.unity", OpenSceneMode.Single);
            var flow = Object.FindFirstObjectByType<FlowSpline>(FindObjectsInactive.Include);
            if (flow.SampleCount == 0)
                flow.Bake();
            foreach (var bridge in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            {
                if (!bridge.name.StartsWith("Puente_") || bridge.name.EndsWith("_Pilar"))
                    continue;
                int hint = 0;
                var center = flow.GetPointAhead(bridge.transform.position, ref hint, 0f);
                flow.GetFlow(center, ref hint, out var forward, out _);
                forward.y = 0f;
                float yaw = Quaternion.LookRotation(forward.normalized).eulerAngles.y;
                var t = bridge.transform;
                t.rotation = Quaternion.Euler(0f, yaw, 0f);
                t.position = new Vector3(t.position.x, center.y + BridgeLift, t.position.z);
                Physics.SyncTransforms();
                Debug.Log($"PV86PUENTE {bridge.name} yaw={yaw:F1} y={t.position.y:F2} hueco-centro={Underside(bridge, center, forward.normalized, 0.5f):F2} hueco-5m={Underside(bridge, center, forward.normalized, 5f):F2}");
                EditorUtility.SetDirty(t);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!string.IsNullOrEmpty(previous))
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }

        // Lo más bajo de la cara inferior del puente sobre el agua, en la franja navegable (|lateral| <= half).
        public static float Underside(Collider bridge, Vector3 center, Vector3 forward, float half)
        {
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            float lowest = 99f;
            for (float lane = -half; lane <= half + 0.01f; lane += 0.5f)
                for (float along = -8f; along <= 8f; along += 0.5f)
                {
                    var from = center + right * lane + forward * along + Vector3.down * 0.5f;
                    if (bridge.Raycast(new Ray(from, Vector3.up), out var hit, 40f))
                        lowest = Mathf.Min(lowest, hit.point.y - center.y);
                }
            return lowest;
        }

        public sealed class Finding
        {
            public MeshRenderer Renderer;
            public Collider WrongLayer;
            public string Path;
            public Bounds Bounds;

            // Altura libre (m sobre el agua) de la pieza dentro del cauce: lo más bajo de su malla encima del agua.
            public float Clearance;
            public int VerticesInReach;

            public string Describe() => WrongLayer != null
                ? $"{Path} capa-sin-choque={LayerMask.LayerToName(WrongLayer.gameObject.layer)} tam={Bounds.size}"
                : $"{Path} sin-collider tam={Bounds.size} pos={Bounds.center} hueco={Clearance:F2} vertices-al-alcance={VerticesInReach}";

            public void Fix()
            {
                if (WrongLayer != null)
                {
                    WrongLayer.gameObject.layer = GameLayers.Environment;
                    return;
                }
                var go = Renderer.gameObject;
                var filter = go.GetComponent<MeshFilter>();
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = filter != null ? filter.sharedMesh : null;
                collider.convex = false;
                if (go.layer != GameLayers.Environment && go.layer != GameLayers.Hazard)
                    go.layer = GameLayers.Environment;
            }
        }

        public static List<Finding> Audit(Scene scene)
        {
            var result = new List<Finding>();
            float water = WaterLevel(scene);
            var samples = CollisionAudit.ChannelSamples(scene, out float reach);
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || IsDecoration(renderer.transform))
                        continue;
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null)
                        continue;
                    var b = renderer.bounds;
                    float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    float smallest = Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z));
                    if (largest < MinSize || largest > MaxSize || smallest < MinThickness)
                        continue;
                    if (samples.Count == 0 && (b.max.y < water + ReachBelow || b.min.y > water + ReachAbove))
                        continue;
                    if (samples.Count > 0 && !NearChannel(b, samples, reach))
                        continue;
                    // Piezas que se mueven con física, la balsa, los animales y los jefes tienen su propio choque.
                    var body = renderer.GetComponentInParent<Rigidbody>();
                    if (body != null && !body.isKinematic)
                        continue;
                    if (renderer.GetComponentInParent<Raft.RaftController>() != null ||
                        renderer.GetComponentInParent<Characters.PlayerAvatar>() != null)
                        continue;
                    var solid = SolidCollider(renderer, out var wrongLayer);
                    if (solid)
                        continue;
                    var finding = new Finding
                    {
                        Renderer = renderer, WrongLayer = wrongLayer, Bounds = b, Path = PathOf(renderer.transform),
                    };
                    Measure(finding, filter.sharedMesh, water, samples, reach);
                    // Nada de la malla queda a la altura de la balsa dentro del cauce: no hay con qué chocar.
                    if (samples.Count > 0 && finding.VerticesInReach == 0 && wrongLayer == null)
                        continue;
                    result.Add(finding);
                }
            }
            return result;
        }

        // Un collider sólido que cubre la pieza: en ella, en su padre (el prop) o en sus hijos, en una capa que choque con
        // la balsa. wrongLayer: el que existe pero en una capa sin choque con la balsa.
        private static bool SolidCollider(MeshRenderer renderer, out Collider wrongLayer)
        {
            wrongLayer = null;
            var prop = renderer.transform;
            for (int i = 0; i < 2 && prop.parent != null && !IsContainer(prop.parent); i++)
                prop = prop.parent;
            var b = renderer.bounds;
            foreach (var collider in prop.GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger || !collider.enabled)
                    continue;
                var cb = collider.bounds;
                if (!cb.Intersects(b))
                    continue;
                if (!Physics.GetIgnoreLayerCollision(GameLayers.Raft, collider.gameObject.layer))
                    return true;
                wrongLayer = collider;
            }
            return false;
        }

        private static readonly string[] Containers = { "Props", "Obstacles", "Sections", "Hazards", "Channel", "Walls" };

        private static bool IsContainer(Transform t) => System.Array.IndexOf(Containers, t.name) >= 0 || t.parent == null;

        private static bool IsDecoration(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                string n = p.name;
                if (System.Array.IndexOf(Decoration, n) >= 0 || n.StartsWith("Water") || n.StartsWith("Cloud") ||
                    n.StartsWith("Fog") || n.StartsWith("Rain") || n == "Neon" || n == "CortinaCascada" || n == "BoyaRoja" ||
                    n.StartsWith("Luciernaga") || n == "Derrumbe")
                    return true;
                // Partes visuales de peligros con choque propio por script (gatillos o cuerpos cinemáticos).
                if (p.GetComponent<HazardBase>() != null && p.GetComponentInChildren<Collider>(true) != null)
                    return true;
            }
            return false;
        }

        private static bool NearChannel(Bounds b, List<Vector3> samples, float reach)
        {
            float limit = reach * reach;
            for (int i = 0; i < samples.Count; i += 2)
                if (b.SqrDistance(new Vector3(samples[i].x, b.center.y, samples[i].z)) <= limit)
                    return true;
            return false;
        }

        private static void Measure(Finding finding, Mesh mesh, float water, List<Vector3> samples, float reach)
        {
            finding.Clearance = float.MaxValue;
            var matrix = finding.Renderer.transform.localToWorldMatrix;
            var vertices = mesh.vertices;
            float inside = Mathf.Max(0.5f, reach - 1.5f);
            for (int i = 0; i < vertices.Length; i++)
            {
                var v = matrix.MultiplyPoint3x4(vertices[i]);
                // El agua local es la altura de la spline más cercana (los cauces con pendiente bajan).
                float here = water;
                if (samples.Count > 0 && Flat(v, samples, out here) > inside)
                    continue;
                if (v.y < here + ReachBelow || v.y > here + ReachAbove + 6f)
                    continue;
                if (v.y > here + 0.2f)
                    finding.Clearance = Mathf.Min(finding.Clearance, v.y - here);
                if (v.y <= here + ReachAbove)
                    finding.VerticesInReach++;
            }
        }

        private static float Flat(Vector3 point, List<Vector3> samples, out float waterY)
        {
            float best = float.MaxValue;
            waterY = 0f;
            for (int i = 0; i < samples.Count; i++)
            {
                float dx = samples[i].x - point.x, dz = samples[i].z - point.z;
                float d = dx * dx + dz * dz;
                if (d < best)
                {
                    best = d;
                    waterY = samples[i].y;
                }
            }
            return Mathf.Sqrt(best);
        }

        private static float WaterLevel(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var spawner = root.GetComponentInChildren<RaftSpawner>(true);
                if (spawner != null)
                    return spawner.transform.position.y;
            }
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Water") && t.GetComponent<MeshRenderer>() != null)
                        return t.GetComponent<MeshRenderer>().bounds.max.y;
            return 0f;
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (var p = t; p != null && parts.Count < 4; p = p.parent)
                parts.Add(p.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
