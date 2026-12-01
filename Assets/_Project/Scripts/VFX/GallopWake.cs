using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.VFX
{
    public sealed class GallopWake : MonoBehaviour
    {
        private const float FadeSeconds = 0.45f;
        private readonly TrailRenderer[] stripes = new TrailRenderer[3];
        private Material material;
        private float stopAt;

        public bool HasTrail => enabled && material != null && stripes[0].positionCount > 1;

        public static void Play(RaftController raft, float duration)
        {
            if (!raft.TryGetComponent<GallopWake>(out var wake))
                wake = raft.gameObject.AddComponent<GallopWake>();
            if (wake.material == null)
                return;
            wake.stopAt = Time.time + duration;
            wake.enabled = true;
            wake.SetEmitting(true);
        }

        private void Awake()
        {
            enabled = false;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null)
                return;
            material = new Material(shader);
            for (int i = 0; i < stripes.Length; i++)
            {
                var stripe = new GameObject("Estela de Galope");
                stripe.transform.SetParent(transform, false);
                stripe.transform.localPosition = new Vector3((i - 1) * 0.2f, 0.05f, -1.1f);
                var trail = stripes[i] = stripe.AddComponent<TrailRenderer>();
                trail.emitting = false;
                trail.sharedMaterial = material;
                trail.time = FadeSeconds;
                trail.startWidth = 0.16f;
                trail.endWidth = 0.08f;
                trail.minVertexDistance = 0.05f;
                Color color = i == 1 ? new Color(0.08f, 0.08f, 0.08f, 0.85f) : Color.white;
                trail.startColor = color;
                trail.endColor = new Color(color.r, color.g, color.b, 0f);
            }
        }

        private void Update()
        {
            if (Time.time >= stopAt)
            {
                SetEmitting(false);
                enabled = false;
            }
        }

        private void SetEmitting(bool emitting)
        {
            foreach (var stripe in stripes)
                stripe.emitting = emitting;
        }

        private void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}
