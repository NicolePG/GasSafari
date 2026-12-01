using System;
using System.Collections.Generic;
using GasSafari.Hazards;
using GasSafari.Level;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GasSafari.Online
{
    // Indices follow the authored scene hierarchy on both peers.
    internal sealed class OnlineWorldState
    {
        private readonly List<OnlineWorldObject> objects = new List<OnlineWorldObject>();
        private readonly List<DamGate> damGates = new List<DamGate>();

        public OnlineWorldState(Scene scene, bool authority)
        {
            var roots = scene.GetRootGameObjects();
            Array.Sort(roots, (left, right) => left.transform.GetSiblingIndex().CompareTo(right.transform.GetSiblingIndex()));
            var damDoors = new HashSet<Transform>();
            foreach (var root in roots)
                foreach (var gate in root.GetComponentsInChildren<DamGate>(true))
                {
                    damGates.Add(gate);
                    damDoors.Add(gate.Door);
                    if (!authority)
                        gate.PrepareReplica();
                }
            foreach (var root in roots)
            {
                Collect(root.transform, false, damDoors);
                if (!authority)
                    DisableSimulation(root);
            }
        }

        private void Collect(Transform target, bool trackedParent, HashSet<Transform> damDoors)
        {
            bool tracked = trackedParent || target.TryGetComponent<Rigidbody>(out _);
            if (!tracked)
                foreach (var script in target.GetComponents<MonoBehaviour>())
                    if (IsSimulation(script) && !(script is CheckpointSystem || script is CourseBounds))
                    {
                        tracked = true;
                        break;
                    }
            if (tracked && !damDoors.Contains(target))
                objects.Add(new OnlineWorldObject(target));
            if (target.TryGetComponent<CraneBoss>(out var crane) && crane.Shadow != null)
                objects.Add(new OnlineWorldObject(crane.Shadow));

            for (int i = 0; i < target.childCount; i++)
                Collect(target.GetChild(i), tracked, damDoors);
        }

        private static bool IsSimulation(MonoBehaviour script)
        {
            if (script == null)
                return false;
            var group = script.GetType().Namespace;
            return group == "GasSafari.Hazards" || group == "GasSafari.PowerUps" ||
                script is CheckpointSystem || script is CourseBounds ||
                script is ActivateOnRaft || script is CraneZone || script is CraneFinale ||
                script is StarMoment || script is StarMomentZone;
        }

        private static void DisableSimulation(GameObject root)
        {
            foreach (var script in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (IsSimulation(script))
                    script.enabled = false;
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                if (collider.isTrigger || collider.attachedRigidbody != null)
                    collider.enabled = false;
            foreach (var body in root.GetComponentsInChildren<Rigidbody>(true))
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }
        }

        public void WriteChanges(ref FastBufferWriter writer, bool includeSnapshot)
        {
            int start = writer.Position;
            writer.WriteValueSafe(0);
            int count = 0;
            for (int i = 0; i < objects.Count; i++)
            {
                if (!objects[i].Capture(includeSnapshot))
                    continue;
                writer.WriteValueSafe(i);
                objects[i].Write(ref writer);
                count++;
            }
            int end = writer.Position;
            writer.Seek(start);
            writer.WriteValueSafe(count);
            writer.Seek(end);
            writer.WriteValueSafe(damGates.Count);
            foreach (var gate in damGates)
                writer.WriteValueSafe(gate != null ? gate.DoorOffset : 0f);
        }

        public void ApplyChanges(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out int count);
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out int index);
                var state = OnlineWorldObject.Read(ref reader);
                if (index >= 0 && index < objects.Count)
                    objects[index].Apply(state);
            }
            reader.ReadValueSafe(out int gateCount);
            for (int i = 0; i < gateCount; i++)
            {
                reader.ReadValueSafe(out float offset);
                if (i < damGates.Count && damGates[i] != null)
                    damGates[i].ApplyReplicaDoor(offset);
            }
        }
    }
}
