using System.Collections.Generic;
using UnityEngine;

namespace GasSafari.Hazards
{
    // Mallas low-poly facetadas para los jefes de Historia (PV-86): sin rig, se animan por transformaciones.
    internal static class BossMeshes
    {
        // Esfera de radio 1 con caras planas.
        internal static Mesh Sphere(int around, int rings, string name)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = Mathf.PI * r / rings;
                for (int a = 0; a <= around; a++)
                {
                    float u = Mathf.PI * 2f * a / around;
                    points.Add(new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u)));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int a = 0; a < around; a++)
                {
                    int i = r * (around + 1) + a;
                    int j = i + around + 1;
                    triangles.Add(i); triangles.Add(i + 1); triangles.Add(j);
                    triangles.Add(i + 1); triangles.Add(j + 1); triangles.Add(j);
                }
            return Faceted(points, triangles, name);
        }

        // Tronco de cono de radio 1 en z = 0 y 'tip' en z = 1, cerrado en ambos extremos.
        internal static Mesh Frustum(float tip, int sides, string name)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float angle = Mathf.PI * 2f * (i + 0.5f) / sides;
                var ring = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                points.Add(ring);
                points.Add(ring * tip + Vector3.forward);
            }
            int baseCenter = points.Count;
            points.Add(Vector3.zero);
            points.Add(Vector3.forward);
            for (int i = 0; i < sides; i++)
            {
                int a = i * 2, b = ((i + 1) % sides) * 2;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                triangles.Add(b); triangles.Add(b + 1); triangles.Add(a + 1);
                triangles.Add(baseCenter); triangles.Add(b); triangles.Add(a);
                triangles.Add(baseCenter + 1); triangles.Add(a + 1); triangles.Add(b + 1);
            }
            return Faceted(points, triangles, name);
        }

        // Lámina de dos caras a partir de un contorno en el plano XZ (ala de murciélago).
        internal static Mesh Fan(IReadOnlyList<Vector3> outline, string name)
        {
            var points = new List<Vector3>(outline.Count + 1);
            var triangles = new List<int>();
            points.Add(Vector3.zero);
            points.AddRange(outline);
            for (int i = 1; i < points.Count - 1; i++)
            {
                triangles.Add(0); triangles.Add(i); triangles.Add(i + 1);
                triangles.Add(0); triangles.Add(i + 1); triangles.Add(i);
            }
            return Faceted(points, triangles, name);
        }

        // Disco de radio 1 en XZ: el borde opaco y el centro tenue (aviso en el agua).
        internal static Mesh Disc(int sides, string name)
        {
            var vertices = new Vector3[sides * 3 + 1];
            var colors = new Color[vertices.Length];
            var triangles = new List<int>();
            vertices[0] = Vector3.zero;
            colors[0] = new Color(1f, 1f, 1f, 0.28f);
            float[] radius = { 0.72f, 0.9f, 1f };
            float[] alpha = { 0.42f, 1f, 0.75f };
            for (int i = 0; i < sides; i++)
            {
                float angle = Mathf.PI * 2f * i / sides;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                for (int r = 0; r < 3; r++)
                {
                    vertices[1 + r * sides + i] = direction * radius[r];
                    colors[1 + r * sides + i] = new Color(1f, 1f, 1f, alpha[r]);
                }
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                triangles.Add(0); triangles.Add(1 + j); triangles.Add(1 + i);
                for (int r = 0; r < 2; r++)
                {
                    int a = 1 + r * sides + i, b = 1 + r * sides + j, c = 1 + (r + 1) * sides + i, d = 1 + (r + 1) * sides + j;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
            }
            return Smooth(vertices, colors, triangles, name);
        }

        // Rectángulo unitario en XZ centrado en el origen: bordes opacos y centro tenue.
        internal static Mesh Band(string name)
        {
            float[] steps = { -0.5f, -0.42f, 0.42f, 0.5f };
            var vertices = new Vector3[16];
            var colors = new Color[16];
            for (int z = 0; z < 4; z++)
                for (int x = 0; x < 4; x++)
                {
                    bool inner = (x == 1 || x == 2) && (z == 1 || z == 2);
                    bool edge = x == 0 || x == 3 || z == 0 || z == 3;
                    vertices[z * 4 + x] = new Vector3(steps[x], 0f, steps[z]);
                    colors[z * 4 + x] = new Color(1f, 1f, 1f, inner ? 0.32f : edge ? 0.8f : 1f);
                }
            var triangles = new List<int>();
            for (int z = 0; z < 3; z++)
                for (int x = 0; x < 3; x++)
                {
                    int a = z * 4 + x;
                    triangles.Add(a); triangles.Add(a + 4); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(a + 4); triangles.Add(a + 5);
                }
            return Smooth(vertices, colors, triangles, name);
        }

        private static Mesh Smooth(Vector3[] vertices, Color[] colors, List<int> triangles, string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh Faceted(List<Vector3> points, List<int> triangles, string name)
        {
            var vertices = new Vector3[triangles.Count];
            var colors = new Color[triangles.Count];
            var indices = new int[triangles.Count];
            for (int i = 0; i < triangles.Count; i++)
            {
                vertices[i] = points[triangles[i]];
                colors[i] = Color.white;
                indices[i] = i;
            }
            var mesh = new Mesh { name = name, vertices = vertices, colors = colors, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
