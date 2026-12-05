using System;
using System.Collections.Generic;
using UnityEngine;

namespace GasSafari.UI
{
    public sealed class CourseProgress
    {
        private readonly float start;
        private readonly float length;
        private readonly float[] markers;

        public bool HasRoute => length > Mathf.Epsilon;
        public IReadOnlyList<float> Markers => markers;

        public CourseProgress(float start, float finish, IReadOnlyList<float> checkpoints)
        {
            this.start = start;
            length = finish - start;
            var ordered = new List<float>(checkpoints.Count);
            if (HasRoute)
            {
                foreach (float checkpoint in checkpoints)
                {
                    float fraction = At(checkpoint);
                    if (fraction > 0f && fraction < 1f)
                        ordered.Add(fraction);
                }
            }
            markers = ordered.ToArray();
            Array.Sort(markers);
        }

        public float At(float distance) => HasRoute ? Mathf.Clamp01((distance - start) / length) : 0f;
    }
}
