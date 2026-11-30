using System.Collections;
using UnityEngine;

namespace GasSafari.Hazards
{
    internal static class HazardReplicaMotion
    {
        public static IEnumerator Move(Transform visual, Vector3 start, Vector3 velocity, float duration,
            bool localSpace = false, bool destroy = false, Vector3 acceleration = default)
        {
            visual.gameObject.SetActive(true);
            for (float elapsed = 0f; visual != null && elapsed < duration; elapsed += Time.deltaTime)
            {
                var position = start + elapsed * velocity + 0.5f * elapsed * elapsed * acceleration;
                if (localSpace)
                    visual.localPosition = position;
                else
                    visual.position = position;
                yield return null;
            }
            if (visual == null)
                yield break;
            if (destroy)
                Object.Destroy(visual.gameObject);
            else
                visual.gameObject.SetActive(false);
        }

        public static void RemoveColliders(GameObject visual)
        {
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
        }
    }
}
