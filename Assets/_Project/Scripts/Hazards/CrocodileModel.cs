using UnityEngine;

namespace GasSafari.Hazards
{
    internal sealed class CrocodileModel : MonoBehaviour
    {
        internal sealed class Palette
        {
            internal readonly Mesh Hull = Prism(0.72f);
            internal readonly Mesh Point = Prism(0.08f);
            internal readonly Material Scales = CreateMaterial(new Color(0.29f, 0.52f, 0.16f));
            internal readonly Material Belly = CreateMaterial(new Color(0.64f, 0.68f, 0.31f));
            internal readonly Material Dark = CreateMaterial(new Color(0.11f, 0.28f, 0.12f));
            internal readonly Material Mouth = CreateMaterial(new Color(0.31f, 0.11f, 0.09f));
            internal readonly Material Teeth = CreateMaterial(new Color(0.97f, 0.91f, 0.73f));
            internal readonly Material Eyes = CreateMaterial(new Color(1f, 0.73f, 0.12f));

            private static Material CreateMaterial(Color color)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                var material = new Material(shader);
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.12f);
                return material;
            }

            private static Mesh Prism(float tip)
            {
                const int sides = 8;
                var rings = new Vector3[sides * 2];
                for (int i = 0; i < sides; i++)
                {
                    float angle = ((i + 0.5f) / sides) * Mathf.PI * 2f;
                    var outer = new Vector3(Mathf.Cos(angle) * 0.54f, Mathf.Sin(angle) * 0.54f);
                    rings[i] = outer + Vector3.back * 0.5f;
                    rings[i + sides] = outer * tip + Vector3.forward * 0.5f;
                }

                var vertices = new Vector3[(sides * 4) * 3];
                var triangles = new int[vertices.Length];
                int cursor = 0;
                void Face(Vector3 a, Vector3 b, Vector3 c)
                {
                    vertices[cursor++] = a;
                    vertices[cursor++] = b;
                    vertices[cursor++] = c;
                }
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    Face(rings[i], rings[j], rings[i + sides]);
                    Face(rings[j], rings[j + sides], rings[i + sides]);
                    Face(Vector3.back * 0.5f, rings[j], rings[i]);
                    Face(Vector3.forward * 0.5f, rings[i + sides], rings[j + sides]);
                }
                for (int i = 0; i < triangles.Length; i++)
                    triangles[i] = i;
                var mesh = new Mesh { name = "Facetas del cocodrilo", vertices = vertices, triangles = triangles };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }

            internal void Dispose()
            {
                Destroy(Hull);
                Destroy(Point);
                Destroy(Scales);
                Destroy(Belly);
                Destroy(Dark);
                Destroy(Mouth);
                Destroy(Teeth);
                Destroy(Eyes);
            }
        }

        private Transform tail;
        private Transform tailTip;
        private Transform jaw;
        private float phase;
        private float mouth;
        internal Vector3 TargetPosition { get; private set; }
        internal Quaternion TargetRotation { get; private set; }
        internal float TargetJaw { get; private set; }

        internal static CrocodileModel Create(Transform parent, Palette p, int index)
        {
            var root = new GameObject("CheckpointCrocodile", typeof(CrocodileModel));
            root.transform.SetParent(parent, false);
            var model = root.GetComponent<CrocodileModel>();
            model.phase = index * 1.8f;
            model.Build(root.transform, p);
            root.SetActive(false);
            return model;
        }

        private void Build(Transform root, Palette p)
        {
            Piece(root, "Lomo", p.Hull, p.Scales, new Vector3(0f, 0.19f, -0.18f), new Vector3(1.25f, 0.78f, 1.67f));
            Piece(root, "Vientre", p.Hull, p.Belly, new Vector3(0f, -0.07f, -0.16f), new Vector3(1.12f, 0.38f, 1.56f));
            Piece(root, "Cabeza", p.Hull, p.Scales, new Vector3(0f, 0.32f, 0.68f), new Vector3(0.98f, 0.69f, 0.95f));
            Piece(root, "Hocico", p.Hull, p.Scales, new Vector3(0f, 0.24f, 1.35f), new Vector3(0.88f, 0.28f, 1.25f));
            jaw = Joint(root, "Mandíbula", new Vector3(0f, 0.1f, 0.77f));
            Piece(jaw, "Mandíbula inferior", p.Hull, p.Belly, new Vector3(0f, -0.13f, 0.57f), new Vector3(0.84f, 0.22f, 1.23f));
            Piece(jaw, "Interior", p.Hull, p.Mouth, new Vector3(0f, -0.038f, 0.55f), new Vector3(0.76f, 0.055f, 1.19f));
            tail = Joint(root, "Cola", new Vector3(0, 0.07f, -0.85f));
            Piece(tail, "Cola", p.Hull, p.Scales, new Vector3(0f, 0f, -0.43f), new Vector3(0.7f, 0.42f, 0.96f), 180f);
            tailTip = Joint(tail, "Punta", Vector3.back * 0.84f);
            Piece(tailTip, "Punta de la cola", p.Point, p.Dark, Vector3.back * 0.41f, new Vector3(0.43f, 0.29f, 0.93f), 180f);

            for (int side = -1; side <= 1; side += 2)
            {
                Piece(root, "Ojo", p.Hull, p.Eyes, new Vector3(side * 0.42f, 0.59f, 0.93f), new Vector3(0.29f, 0.27f, 0.3f));
                Piece(root, "Pupila", p.Hull, p.Dark, new Vector3(side * 0.48f, 0.63f, 1.055f), new Vector3(0.074f, 0.20f, 0.074f));
                Piece(root, "Ceja", p.Hull, p.Dark, new Vector3(side * 0.38f, 0.73f, 0.9f), new Vector3(0.33f, 0.10f, 0.46f));
                Piece(root, "Nariz", p.Hull, p.Dark, new Vector3(side * 0.19f, 0.34f, 1.83f), new Vector3(0.17f, 0.08f, 0.18f));
                Piece(root, "Pata delantera", p.Hull, p.Dark, new Vector3(side * 0.64f, 0.02f, 0.34f), new Vector3(0.8f, 0.22f, 0.28f), side * -24f);
                Piece(root, "Pata trasera", p.Hull, p.Dark, new Vector3(side * 0.56f, 0.01f, -0.58f), new Vector3(0.75f, 0.25f, 0.29f), side * 25f);
                for (int i = 0; i < 5; i++)
                {
                    float x = side * (0.36f - i * 0.023f);
                    Piece(root, "Colmillo", p.Point, p.Teeth, new Vector3(x, 0.079f, 0.94f + i * 0.19f),
                        new Vector3(0.12f, 0.12f, 0.23f), pitch: 90f);
                    Piece(jaw, "Diente", p.Point, p.Teeth, new Vector3(x * 0.92f, -0.02f, 0.27f + i * 0.19f),
                        new Vector3(0.09f, 0.09f, 0.15f), pitch: -90f);
                }
                for (int i = 0; i < 4; i++)
                    Piece(root, "Escama", p.Point, p.Dark, new Vector3(side * 0.22f, 0.52f, -0.65f + i * 0.27f),
                        new Vector3(0.24f, 0.25f, 0.31f), pitch: -66f);
            }
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private static void Piece(Transform root, string name, Mesh mesh, Material material, Vector3 position,
            Vector3 scale, float yaw = 0f, float pitch = 0f)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(root, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            part.transform.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        internal void SetPose(Vector3 position, Quaternion rotation, float gape, bool snap)
        {
            TargetPosition = position;
            TargetRotation = rotation;
            TargetJaw = gape;
            if (snap)
                transform.SetPositionAndRotation(position, rotation);
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            float blend = 1f - Mathf.Exp(-22f * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, TargetPosition, blend),
                Quaternion.Slerp(transform.rotation, TargetRotation, blend));
            phase += Time.deltaTime * 8.5f;
            mouth = Mathf.Lerp(mouth, TargetJaw, blend);
            tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(phase) * 21f, 0f);
            tailTip.localRotation = Quaternion.Euler(0f, Mathf.Sin(phase - 0.75f) * 23f, 0f);
            jaw.localRotation = Quaternion.Euler(9f + 32f * mouth, 0f, 0f);
        }
    }
}
