#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using GasSafari.Audio;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GasSafari.Online
{
    public static class OnlineHazardProbe
    {
        public static readonly string[] Levels = { "W1-3", "W2-1", "W3-1", "W4-5", "W5-4", "W6-4" };
        public static readonly string[] DamGateRounds = { "W5-4", "W5-4", "W5-4" };

        public static bool Select(NetSession session, string id)
        {
            var match = session.Match;
            for (int i = 0; i < match.Levels.Count; i++)
            {
                if (match.Levels[i].id != id)
                    continue;
                match.SelectLevel(i);
                return true;
            }
            return false;
        }

        public static bool Trigger(NetworkRaft raft, string id)
        {
            if (!raft.IsServer || raft.Raft.Body.isKinematic)
                return false;
            switch (id)
            {
                case "W1-1":
                    return Approach<Trampoline>(raft);
                case "W1-3":
                case "W3-1":
                    var wave = Object.FindFirstObjectByType<WaveHazard>();
                    if (wave == null)
                        return false;
                    MoveRaft(raft, wave.transform.position + wave.transform.forward);
                    wave.SpawnCrest();
                    return true;
                case "W2-1":
                    var barrel = Object.FindFirstObjectByType<ExplosiveBarrel>();
                    var crate = Object.FindFirstObjectByType<BreakableCrate>();
                    if (barrel == null || crate == null)
                        return false;
                    MoveRaft(raft, barrel.transform.position - barrel.transform.forward * 3f);
                    barrel.Warn();
                    crate.Break(crate.transform.position);
                    return true;
                case "W4-5":
                    return Approach<RockFall>(raft);
                case "W5-4":
                    return Approach<DamGate>(raft);
                case "W6-4":
                    return Approach<CoconutFall>(raft);
                default:
                    return false;
            }
        }

        private static bool Approach<T>(NetworkRaft raft) where T : HazardBase
        {
            var hazard = Object.FindFirstObjectByType<T>();
            if (hazard == null)
                return false;
            MoveRaft(raft, hazard.transform.position);
            return true;
        }

        private static void MoveRaft(NetworkRaft raft, Vector3 point)
        {
            var body = raft.Raft.Body;
            body.position = point + Vector3.up * 0.35f;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            raft.SnapToRespawn();
        }

        public static IEnumerator WatchGuest(NetSession session, string folder, float deadline, bool gatesOnly)
        {
            var levels = gatesOnly ? DamGateRounds : Levels;
            LevelManager previous = null;
            for (int i = 0; i < levels.Length; i++)
            {
                string id = levels[i];
                bool Running() => LevelManager.Current != null && LevelManager.Current.Data.id == id &&
                    LevelManager.Current != previous && LevelManager.Current.State == LevelState.Running;
                yield return OnlineStoryProbe.WaitUntil(Running, deadline);
                if (!Running())
                    yield break;
                previous = LevelManager.Current;
                yield return Observe(id, folder, ReportName(gatesOnly, id, i));
            }
            yield return OnlineStoryProbe.WaitUntil(() => MenuApp.Current?.Top is OnlineRoomScreen, deadline);
            yield return session.LeaveAsync();
            Application.Quit();
        }

        public static string ReportName(bool gatesOnly, string id, int index) => gatesOnly ? $"{id}-{index + 1}" : id;

        private static IEnumerator Observe(string id, string folder, string reportName)
        {
            int warnings = 0;
            var sounds = new HashSet<SoundId>();
            void CountWarning(HazardBase hazard) => warnings++;
            void CountSound(SoundId sound) => sounds.Add(sound);
            GameEvents.OnHazardWarning += CountWarning;
            HazardBase.ReplicaSoundPlayed += CountSound;
            var names = new Dictionary<string, string>
            {
                ["W1-3"] = "Crest", ["W2-1"] = "CrateDebris", ["W3-1"] = "Crest",
                ["W4-5"] = "Roca", ["W6-4"] = "Coco"
            };
            names.TryGetValue(id, out string visualName);
            var gates = id == "W5-4" ? Object.FindObjectsByType<DamGate>(FindObjectsSortMode.None) : Array.Empty<DamGate>();
            var opened = new bool[gates.Length];
            var closed = new bool[gates.Length];
            var visibleDoors = new bool[gates.Length];
            for (int i = 0; i < gates.Length; i++)
                if (gates[i].Door != null && gates[i].Door.TryGetComponent<Renderer>(out var renderer))
                    visibleDoors[i] = renderer.enabled && !renderer.isPartOfStaticBatch;
            bool seen = false;
            bool replicaHasPhysics = false;
            bool kinematic = LevelManager.Current.Raft.Body.isKinematic;
            foreach (var hazard in Object.FindObjectsByType<HazardBase>(FindObjectsSortMode.None))
                replicaHasPhysics |= hazard.enabled;
            try
            {
                File.WriteAllText(Path.Combine(folder, reportName + ".ready"), "ready");
                float end = Time.realtimeSinceStartup + (gates.Length > 0 ? 16f : 12f);
                while (Time.realtimeSinceStartup < end)
                {
                    if (visualName != null && GameObject.Find(visualName) is GameObject visual)
                    {
                        seen |= visual.GetComponentInChildren<Renderer>() != null;
                        replicaHasPhysics |= visual.GetComponentInChildren<Rigidbody>() != null ||
                            Array.Exists(visual.GetComponentsInChildren<Collider>(), collider => collider.enabled);
                    }
                    for (int i = 0; i < gates.Length; i++)
                    {
                        opened[i] |= gates[i].DoorOffset >= 0.8f * gates[i].DoorLift;
                        closed[i] |= Mathf.Abs(gates[i].DoorOffset) <= 0.1f * gates[i].DoorLift;
                    }
                    yield return null;
                }
                int doorsVerified = 0;
                for (int i = 0; i < gates.Length; i++)
                    if (visibleDoors[i] && opened[i] && closed[i])
                        doorsVerified++;
                if (id == "W5-4")
                    seen = gates.Length > 0 && doorsVerified == gates.Length;
                File.WriteAllText(Path.Combine(folder, reportName + ".result"),
                    $"visible={seen};kinematic={kinematic};simulates={replicaHasPhysics};warnings={warnings};sounds={string.Join(",", sounds)};doors={doorsVerified}/{gates.Length}");
            }
            finally
            {
                GameEvents.OnHazardWarning -= CountWarning;
                HazardBase.ReplicaSoundPlayed -= CountSound;
            }
        }
    }
}
#endif
