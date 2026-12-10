using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GasSafari.Raft
{
    // PV-86 TAREA 7: una balsa más alegre sin tocar su silueta ni su collider. Los tubos (Chamber_*) van en franjas de
    // colores vivos y en el centro (el hueco del flotador, donde no se sienta nadie) se alza un mástil con banderín,
    // guirnalda de banderitas hacia los tubos y farolitos. Todo sin colliders ni sombras (~25 renderers con 8 materiales
    // compartidos). En la Carrera por Equipos, SetTeam pinta tubos, banderín y guirnalda del color del equipo.
    // Se arma igual en el anfitrión, en el invitado y para los bots: lo llama RaftSpawner al crear cada balsa.
    public class RaftDecor : MonoBehaviour
    {
        public const string NAME = "Decor";
        private const string MODEL_NAME = "Model";

        private static readonly Color[] Stripes =
        {
            new Color(0.95f, 0.22f, 0.25f), new Color(1f, 0.82f, 0.15f), new Color(0.2f, 0.78f, 0.35f),
            new Color(0.2f, 0.55f, 1f), new Color(1f, 0.42f, 0.75f), new Color(1f, 0.55f, 0.12f),
        };
        private static readonly Color Mast = new Color(0.97f, 0.95f, 0.9f);
        private static readonly Color Lantern = new Color(1f, 0.78f, 0.3f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        private static Material source;

        private const float MastHeight = 2.9f;
        private const int BuntingLines = 4;
        private const int BuntingFlags = 4;

        private readonly List<Renderer> chambers = new List<Renderer>();
        private readonly List<Renderer> bunting = new List<Renderer>();
        private Transform root;
        private Transform flag;
        private Renderer flagRenderer;
        private bool hasTeam;
        private Color team;
        private float clock;

        public bool HasTeam => hasTeam;
        public Color Team => team;
        public int ChamberCount => chambers.Count;
        public Transform Root => root;

        public static RaftDecor Dress(RaftController raft)
        {
            if (raft == null)
                return null;
            var decor = raft.GetComponent<RaftDecor>();
            if (decor == null)
                decor = raft.gameObject.AddComponent<RaftDecor>();
            decor.Build();
            return decor;
        }

        // Acento de equipo (Azul o Naranja): tubos alternos, banderín y guirnalda de ese color.
        public void SetTeam(Color color)
        {
            hasTeam = true;
            team = color;
            Recolor();
        }

        private void Build()
        {
            if (root != null)
                return;
            // Mini balsa de Fiesta: otro modelo y otro radio, sin decoración.
            if (transform.Find("MiniModel") != null)
                return;
            var raft = GetComponent<RaftController>();
            float radius = raft != null ? raft.Radius : 2f;
            var model = transform.Find(MODEL_NAME);
            chambers.Clear();
            if (model != null)
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    if (renderer.name.StartsWith("Chamber"))
                        chambers.Add(renderer);
            chambers.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (source == null)
                source = chambers.Count > 0 ? chambers[0].sharedMaterial : FirstMaterial();
            if (source == null)
                return;

            // Altura de la cubierta: lo más alto del modelo de la balsa (en su espacio local).
            float deck = 0.35f;
            if (model != null && model.gameObject.activeSelf)
            {
                bool any = false;
                var bounds = new Bounds();
                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                {
                    if (!any)
                        bounds = renderer.bounds;
                    else
                        bounds.Encapsulate(renderer.bounds);
                    any = true;
                }
                if (any)
                    deck = Mathf.Clamp(bounds.max.y - transform.position.y, 0.1f, 1.2f);
            }

            root = new GameObject(NAME).transform;
            root.SetParent(transform, false);
            float top = deck + MastHeight;
            Piece(PrimitiveType.Cylinder, "Mastil", new Vector3(0f, deck + MastHeight * 0.5f, 0f), Quaternion.identity,
                new Vector3(0.14f, MastHeight * 0.5f, 0.14f), Mast);
            Piece(PrimitiveType.Sphere, "Farol", new Vector3(0f, top + 0.12f, 0f), Quaternion.identity, Vector3.one * 0.3f, Lantern, true);
            flag = new GameObject("Banderin").transform;
            flag.SetParent(root, false);
            flag.localPosition = new Vector3(0f, top - 0.35f, 0f);
            flagRenderer = Piece(PrimitiveType.Cube, "Tela", new Vector3(0.5f, 0f, 0f), Quaternion.identity,
                new Vector3(0.95f, 0.55f, 0.04f), Stripes[0], false, flag);

            // Guirnalda: del mástil hacia adentro de los tubos, por encima de las cabezas de quien va sentado.
            var from = new Vector3(0f, top - 0.5f, 0f);
            for (int line = 0; line < BuntingLines; line++)
            {
                float angle = (45f + line * 360f / BuntingLines) * Mathf.Deg2Rad;
                var to = new Vector3(Mathf.Sin(angle) * radius * 0.62f, deck + 1.35f, Mathf.Cos(angle) * radius * 0.62f);
                var facing = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
                for (int i = 0; i < BuntingFlags; i++)
                {
                    float t = (i + 1f) / (BuntingFlags + 1f);
                    var point = Vector3.Lerp(from, to, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.18f;
                    bunting.Add(Piece(PrimitiveType.Cube, "Banderita", point, facing * Quaternion.Euler(0f, 90f, 45f),
                        new Vector3(0.2f, 0.2f, 0.03f), Stripes[(line + i) % Stripes.Length]));
                }
                Piece(PrimitiveType.Sphere, "Farolito", to + Vector3.down * 0.12f, Quaternion.identity, Vector3.one * 0.18f,
                    Lantern, true);
            }
            Recolor();
        }

        private void Recolor()
        {
            if (root == null)
                return;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < chambers.Count; i++)
            {
                if (chambers[i] == null)
                    continue;
                var color = hasTeam ? (i % 2 == 0 ? team : Color.white) : Stripes[i % Stripes.Length];
                chambers[i].GetPropertyBlock(block);
                block.SetColor(BaseColor, color);
                block.SetColor(ColorId, color);
                chambers[i].SetPropertyBlock(block);
            }
            if (flagRenderer != null)
                flagRenderer.sharedMaterial = MaterialFor(hasTeam ? team : Stripes[0], false);
            for (int i = 0; i < bunting.Count; i++)
                bunting[i].sharedMaterial = MaterialFor(hasTeam ? (i % 2 == 0 ? team : Color.white) : Stripes[i % Stripes.Length], false);
        }

        private void Update()
        {
            if (flag == null)
                return;
            clock += Time.deltaTime;
            flag.localRotation = Quaternion.Euler(0f, Mathf.Sin(clock * 3.1f) * 14f, Mathf.Sin(clock * 5.3f) * 3f);
        }

        private Renderer Piece(PrimitiveType type, string name, Vector3 position, Quaternion rotation, Vector3 scale, Color color,
            bool glow = false, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = MaterialFor(color, glow);
            return renderer;
        }

        private static Material MaterialFor(Color color, bool glow)
        {
            var key = glow ? new Color(color.r, color.g, color.b, 0.5f) : color;
            if (Materials.TryGetValue(key, out var material) && material != null)
                return material;
            material = new Material(source) { name = "Decor balsa " + ColorUtility.ToHtmlStringRGB(color) };
            if (material.HasProperty(BaseColor))
                material.SetColor(BaseColor, color);
            if (material.HasProperty(ColorId))
                material.SetColor(ColorId, color);
            if (glow && material.HasProperty(EmissionColor))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor(EmissionColor, color * 1.6f);
            }
            Materials[key] = material;
            return material;
        }

        private Material FirstMaterial()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                if (renderer.sharedMaterial != null && renderer.name != RaftWaterMask.MASK_NAME)
                    return renderer.sharedMaterial;
            return null;
        }
    }
}
