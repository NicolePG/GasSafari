using System.IO;
using UnityEngine;

namespace GasSafari.Tests
{
    internal static class ClippingEvidence
    {
        public static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "M9-09"));

        public static void View(string name, Vector3 focus, Vector3 offset, Camera source = null)
        {
            var go = new GameObject("AuditCamera");
            var camera = go.AddComponent<Camera>();
            if (source != null)
                camera.CopyFrom(source);
            camera.enabled = false;
            camera.fieldOfView = 55f;
            camera.transform.position = focus + offset;
            camera.transform.LookAt(focus);
            try { Save(camera, name); }
            finally { Object.Destroy(go); }
        }

        public static void Save(Camera camera, string name)
        {
            var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
            try
            {
                Draw(camera, image, 0, 0, image.width, image.height);
                Write(image, name);
            }
            finally { Object.Destroy(image); }
        }

        public static void Draw(Camera camera, Texture2D destination, int x, int y, int width, int height)
        {
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                destination.ReadPixels(new Rect(0, 0, width, height), x, y, false);
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        public static void Write(Texture2D image, string name)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
        }
    }
}
