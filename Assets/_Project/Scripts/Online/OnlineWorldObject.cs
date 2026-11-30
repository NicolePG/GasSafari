using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed class OnlineWorldObject
    {
        internal struct State
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public bool Active;
            public bool Visible;
        }

        private readonly Transform target;
        private readonly Renderer renderer;
        private State sent;

        public OnlineWorldObject(Transform target)
        {
            this.target = target;
            renderer = target.GetComponent<Renderer>();
            sent = Sample();
        }

        private State Sample() => target == null
            ? new State { Rotation = Quaternion.identity, Scale = Vector3.one }
            : new State
            {
                Position = target.localPosition,
                Rotation = target.localRotation,
                Scale = target.localScale,
                Active = target.gameObject.activeSelf,
                Visible = renderer != null && renderer.enabled
            };

        public bool Capture()
        {
            var next = Sample();
            if (next.Active == sent.Active && next.Visible == sent.Visible &&
                (next.Position - sent.Position).sqrMagnitude < 0.0001f &&
                Quaternion.Angle(next.Rotation, sent.Rotation) < 0.5f &&
                (next.Scale - sent.Scale).sqrMagnitude < 0.0001f)
                return false;
            sent = next;
            return true;
        }

        public void Write(ref FastBufferWriter writer)
        {
            writer.WriteValueSafe(sent.Position);
            writer.WriteValueSafe(sent.Rotation);
            writer.WriteValueSafe(sent.Scale);
            writer.WriteValueSafe(sent.Active);
            writer.WriteValueSafe(sent.Visible);
        }

        public static State Read(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out Vector3 position);
            reader.ReadValueSafe(out Quaternion rotation);
            reader.ReadValueSafe(out Vector3 scale);
            reader.ReadValueSafe(out bool active);
            reader.ReadValueSafe(out bool visible);
            return new State { Position = position, Rotation = rotation, Scale = scale, Active = active, Visible = visible };
        }

        public void Apply(State state)
        {
            if (target == null)
                return;
            target.localPosition = state.Position;
            target.localRotation = state.Rotation;
            target.localScale = state.Scale;
            if (renderer != null)
                renderer.enabled = state.Visible;
            if (target.gameObject.activeSelf != state.Active)
                target.gameObject.SetActive(state.Active);
        }
    }
}
