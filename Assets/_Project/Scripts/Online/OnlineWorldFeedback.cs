using System;
using System.Collections.Generic;
using GasSafari.Hazards;
using GasSafari.PowerUps;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GasSafari.Online
{
    internal sealed class OnlineWorldFeedback : IDisposable
    {
        private readonly NetworkManager manager;
        private readonly bool authority;
        private readonly List<HazardBase> hazards = new List<HazardBase>();
        private readonly Dictionary<HazardBase, int> indices = new Dictionary<HazardBase, int>();
        private readonly List<Cue> pending = new List<Cue>();
        private readonly List<PowerUpBase> pickups = new List<PowerUpBase>();
        private readonly Dictionary<PowerUpBase, int> pickupIndices = new Dictionary<PowerUpBase, int>();
        private readonly List<(int Index, Vector3 Point, Color Color)> pendingPickups =
            new List<(int Index, Vector3 Point, Color Color)>();

        private readonly struct Cue
        {
            public readonly int Index;
            public readonly HazardCue Kind;
            public readonly Vector3 Point;
            public readonly float Parameter;

            public Cue(int index, HazardCue kind, Vector3 point, float parameter)
            {
                Index = index;
                Kind = kind;
                Point = point;
                Parameter = parameter;
            }
        }

        public OnlineWorldFeedback(NetworkManager manager, Scene scene)
        {
            this.manager = manager;
            authority = manager.IsServer;
            var roots = scene.GetRootGameObjects();
            Array.Sort(roots, (left, right) => left.transform.GetSiblingIndex().CompareTo(right.transform.GetSiblingIndex()));
            foreach (var root in roots)
            {
                foreach (var hazard in root.GetComponentsInChildren<HazardBase>(true))
                {
                    int index = hazards.Count;
                    hazards.Add(hazard);
                    if (authority)
                    {
                        indices.Add(hazard, index);
                        hazard.Presentation += Capture;
                    }
                }
                foreach (var pickup in root.GetComponentsInChildren<PowerUpBase>(true))
                {
                    if (authority)
                    {
                        pickupIndices.Add(pickup, pickups.Count);
                        pickup.Presentation += CapturePickup;
                    }
                    pickups.Add(pickup);
                }
            }
        }

        private void Capture(HazardBase hazard, HazardCue kind, Vector3 point, float parameter)
        {
            if (manager.ConnectedClientsIds.Count > 1)
                pending.Add(new Cue(indices[hazard], kind, point, parameter));
        }

        private void CapturePickup(PowerUpBase pickup, Vector3 point, Color color)
        {
            if (manager.ConnectedClientsIds.Count > 1)
                pendingPickups.Add((pickupIndices[pickup], point, color));
        }

        public void Write(ref FastBufferWriter writer)
        {
            writer.WriteValueSafe(pending.Count);
            foreach (var cue in pending)
            {
                writer.WriteValueSafe(cue.Index);
                writer.WriteValueSafe((byte)cue.Kind);
                writer.WriteValueSafe(cue.Point);
                writer.WriteValueSafe(cue.Parameter);
            }
            pending.Clear();
            writer.WriteValueSafe(pendingPickups.Count);
            foreach (var pickup in pendingPickups)
            {
                writer.WriteValueSafe(pickup.Index);
                writer.WriteValueSafe(pickup.Point);
                writer.WriteValueSafe(pickup.Color);
            }
            pendingPickups.Clear();
        }

        public void Apply(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out int count);
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out int index);
                reader.ReadValueSafe(out byte kind);
                reader.ReadValueSafe(out Vector3 point);
                reader.ReadValueSafe(out float parameter);
                if (index >= 0 && index < hazards.Count && hazards[index] != null)
                    hazards[index].ReplayPresentation(manager, (HazardCue)kind, point, parameter);
            }
            reader.ReadValueSafe(out int pickupCount);
            for (int i = 0; i < pickupCount; i++)
            {
                reader.ReadValueSafe(out int index);
                reader.ReadValueSafe(out Vector3 point);
                reader.ReadValueSafe(out Color color);
                if (index >= 0 && index < pickups.Count && pickups[index] != null)
                    pickups[index].PlayPresentation(point, color);
            }
        }

        public void Dispose()
        {
            if (authority)
            {
                foreach (var hazard in hazards)
                    if (!ReferenceEquals(hazard, null))
                        hazard.Presentation -= Capture;
                foreach (var pickup in pickups)
                    if (!ReferenceEquals(pickup, null))
                        pickup.Presentation -= CapturePickup;
            }
            pending.Clear();
            pendingPickups.Clear();
        }
    }
}
