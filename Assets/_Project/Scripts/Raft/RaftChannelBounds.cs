using GasSafari.Level;
using UnityEngine;

namespace GasSafari.Raft
{
    // El plano de agua puede extenderse por debajo de las aceras. El cauce se mide desde su eje.
    internal sealed class RaftChannelBounds
    {
        private const float HullClearance = 0.15f;
        private const float TransitionHalfLength = 3f;
        private readonly FlowSpline flow;
        private readonly LevelData level;
        private readonly float radius;
        private int hint;

        public RaftChannelBounds(FlowSpline flow, LevelData level, float radius)
        {
            this.flow = flow;
            this.level = level;
            this.radius = radius;
        }

        public Vector3 Constrain(Vector3 position)
        {
            float distance = flow.GetBankFrame(position, ref hint, out var center, out var right);
            float taper = Mathf.InverseLerp(level.RaftBanksNarrowAfter - TransitionHalfLength,
                level.RaftBanksNarrowAfter + TransitionHalfLength, distance);
            float width = Mathf.Lerp(flow.Width, level.RaftBanksNarrowWidth, taper);
            float limit = Mathf.Max(0f, width * 0.5f - radius - HullClearance);
            float lateral = Vector3.Dot(position - center, right);
            return position + right * (Mathf.Clamp(lateral, -limit, limit) - lateral);
        }

        public Vector3 LimitVelocity(Vector3 origin, Vector3 velocity, float dt)
        {
            var projected = origin + new Vector3(velocity.x, 0f, velocity.z) * dt;
            return velocity + (Constrain(projected) - projected) / dt;
        }
    }
}
