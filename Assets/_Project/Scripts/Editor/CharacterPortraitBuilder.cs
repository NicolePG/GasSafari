using System;
using System.Collections.Generic;
using System.IO;
using GasSafari.Characters;
using GasSafari.Progression;
using GasSafari.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GasSafari.Editor
{
    public static class CharacterPortraitBuilder
    {
        private const string Folder = "Assets/_Project/Art/UI/Portraits/";
        private const int Size = 256;

        [MenuItem("Gas Safari/Setup/Generar retratos de personajes")]
        public static void Build() => Generate();

        internal static List<string> Generate()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Resources/GameCatalog.asset");
            var paths = new List<string>(catalog.characters.Length);
            Directory.CreateDirectory(Folder);
            foreach (var character in catalog.characters)
            {
                var path = Folder + CharacterPortrait.SpriteName(character.id) + ".png";
                File.WriteAllBytes(path, Render(character));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                MenuArtImporter.Configure(path);
                paths.Add(path);
            }
            return paths;
        }

        private static byte[] Render(CharacterData character)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try
            {
                var avatar = (GameObject)PrefabUtility.InstantiatePrefab(character.prefab, scene);
                var visual = avatar.transform.Find("Model");
                var skin = visual.GetComponentInChildren<SkinnedMeshRenderer>();
                var camera = MakeCamera(scene, skin, target);

                AddLight(scene, "Key", camera.transform.forward + Vector3.down - camera.transform.right, 1.3f);
                AddLight(scene, "Fill", camera.transform.forward + camera.transform.right, 0.65f);
                AddLight(scene, "Rim", -camera.transform.forward + Vector3.down, 0.55f);

                // URP may write an opaque alpha channel. Recover coverage from the two clear colors.
                var dark = Read(camera, texture, Color.black);
                var light = Read(camera, texture, Color.white);
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int index = y * Size + x;
                    var rgb = dark[index];
                    var delta = light[index] - rgb;
                    float alpha = 1f - Mathf.Clamp01((delta.r + delta.g + delta.b) / 3f);
                    float radius = new Vector2(x + 0.5f - Size * 0.5f, y + 0.5f - Size * 0.5f).magnitude;
                    float circle = Mathf.Clamp01(Size * 0.5f - radius);
                    dark[index] = alpha > 0.01f
                        ? new Color(rgb.r / alpha, rgb.g / alpha, rgb.b / alpha, alpha * circle)
                        : Color.clear;
                }
                texture.SetPixels(dark);
                texture.Apply();
                return texture.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(texture);
            }
        }

        private static Camera MakeCamera(Scene scene, SkinnedMeshRenderer skin, RenderTexture target)
        {
            var camera = NewObject("Portrait Camera", scene).AddComponent<Camera>();
            camera.scene = scene;
            camera.cameraType = CameraType.Preview;
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.orthographic = true;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 12f;
            camera.targetTexture = target;

            var look = Quaternion.LookRotation(new Vector3(-0.22f, -0.06f, -1f));
            var bounds = HeadBounds(skin, Quaternion.Inverse(look));
            camera.orthographicSize = Mathf.Max(bounds.size.x, bounds.size.y) * 0.58f;
            camera.transform.SetPositionAndRotation(look * (bounds.center - Vector3.forward * 5f), look);
            return camera;
        }

        private static Bounds HeadBounds(SkinnedMeshRenderer skin, Quaternion view)
        {
            var mesh = new Mesh();
            try
            {
                skin.BakeMesh(mesh);
                var vertices = mesh.vertices;
                var weights = skin.sharedMesh.boneWeights;
                var bones = skin.bones;
                var head = Array.Find(bones, bone => bone != null && bone.name == "Head");
                if (head == null)
                    throw new InvalidOperationException("Missing Head bone in " + skin.name);

                var bounds = new Bounds();
                bool first = true;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var bone = bones[weights[i].boneIndex0];
                    if (bone != head && (bone == null || !bone.IsChildOf(head)))
                        continue;
                    var point = view * skin.transform.TransformPoint(vertices[i]);
                    if (first)
                        bounds = new Bounds(point, Vector3.zero);
                    else
                        bounds.Encapsulate(point);
                    first = false;
                }
                if (first)
                    throw new InvalidOperationException("Missing head vertices in " + skin.name);
                return bounds;
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        private static Color[] Read(Camera camera, Texture2D texture, Color background)
        {
            camera.backgroundColor = background;
            camera.Render();
            RenderTexture.active = camera.targetTexture;
            texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
            return texture.GetPixels();
        }

        private static void AddLight(Scene scene, string name, Vector3 direction, float intensity)
        {
            var light = NewObject(name, scene).AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.transform.rotation = Quaternion.LookRotation(direction);
        }

        private static GameObject NewObject(string name, Scene scene)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }
    }
}
