using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GasSafari.UI
{
    internal sealed class PhotoFilters
    {
        private static readonly string[] Keys = { "photo.original", "photo.warm", "photo.mono" };
        private readonly UniversalAdditionalCameraData cameraData;
        private readonly bool previousPostProcessing;
        private readonly Volume volume;
        private readonly VolumeProfile profile;
        private readonly ColorAdjustments color;
        private int index;

        public string Key => Keys[index];

        public PhotoFilters(Camera camera, Transform parent)
        {
            cameraData = camera.GetUniversalAdditionalCameraData();
            previousPostProcessing = cameraData.renderPostProcessing;
            int mask = cameraData.volumeLayerMask.value;
            if (mask == 0)
                return;

            var holder = new GameObject("PhotoFilter");
            holder.transform.SetParent(parent, false);
            int layer = 0;
            while ((mask & (1 << layer)) == 0)
                layer++;
            holder.layer = layer;
            volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1000f;
            volume.weight = 0f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            color = profile.Add<ColorAdjustments>();
        }

        public void Next()
        {
            if (volume == null)
                return;
            index = (index + 1) % Keys.Length;
            volume.weight = index == 0 ? 0f : 1f;
            color.saturation.Override(index == 2 ? -100f : 0f);
            color.colorFilter.Override(index == 1 ? new Color(1f, 0.82f, 0.65f) : Color.white);
            cameraData.renderPostProcessing = previousPostProcessing || index != 0;
        }

        public void Restore()
        {
            if (cameraData != null)
                cameraData.renderPostProcessing = previousPostProcessing;
            if (volume == null)
                return;
            volume.enabled = false;
            Object.Destroy(volume.gameObject);
            Object.Destroy(color);
            Object.Destroy(profile);
        }
    }
}
