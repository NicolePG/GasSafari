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

        public static IEnumerator WatchGuest(NetSession session, string folder, float deadline)
        {
            foreach (string id in Levels)
            {
                bool Running() => LevelManager.Current != null && LevelManager.Current.Data.id == id &&
                    LevelManager.Current.State == LevelState.Running;
                yield return OnlineStoryProbe.WaitUntil(Running, deadline);
                if (!Running())
                    yield break;
                yield return Observe(id, folder);
            }
            yield return OnlineStoryProbe.WaitUntil(() => MenuApp.Current?.Top is OnlineRoomScreen, deadline);
            yield return session.LeaveAsync();
            Application.Quit();
        }

        private static IEnumerator Observe(string id, string folder)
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
            var gate = id == "W5-4" ? Object.FindFirstObjectByType<DamGate>()?.Door : null;
            var doorStart = gate != null ? gate.localPosition : Vector3.zero;
            bool seen = false;
            bool replicaHasPhysics = false;
            bool kinematic = LevelManager.Current.Raft.Body.isKinematic;
            foreach (var hazard in Object.FindObjectsByType<HazardBase>(FindObjectsSortMode.None))
                replicaHasPhysics |= hazard.enabled;
            try
            {
                File.WriteAllText(Path.Combine(folder, id + ".ready"), "ready");
                float end = Time.realtimeSinceStartup + 12f;
                while (Time.realtimeSinceStartup < end)
                {
                    if (visualName != null && GameObject.Find(visualName) is GameObject visual)
                    {
                        seen |= visual.GetComponentInChildren<Renderer>() != null;
                        replicaHasPhysics |= visual.GetComponentInChildren<Rigidbody>() != null ||
                            Array.Exists(visual.GetComponentsInChildren<Collider>(), collider => collider.enabled);
                    }
                    if (gate != null)
                        seen |= (gate.localPosition - doorStart).sqrMagnitude > 0.09f;
                    yield return null;
                }
                File.WriteAllText(Path.Combine(folder, id + ".result"),
                    $"visible={seen};kinematic={kinematic};simulates={replicaHasPhysics};warnings={warnings};sounds={string.Join(",", sounds)}");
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
