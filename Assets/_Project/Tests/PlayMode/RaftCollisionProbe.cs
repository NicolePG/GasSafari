using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GasSafari.Core;
using GasSafari.Level;
using UnityEngine;

namespace GasSafari.Tests
{
    internal sealed class RaftCollisionProbe : MonoBehaviour
    {
        internal const string Folder = "Screenshots/M9-09";
        internal const string Flag = Folder + "/audit.enabled";
        internal const float AuditSpeed = 6f;
        private const float MinimumCrossing = 0.18f;
        private const float MaxStep = 2f;
        private const int RepeatedRespawn = 3;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private readonly HashSet<Collider> crossed = new HashSet<Collider>();
        private readonly Dictionary<int, int> retries = new Dictionary<int, int>();
        private LevelManager level;
        private Rigidbody body;
        private string caseName;
        private Vector3 previous;
        private bool hasPrevious;
        private int solidMask;

        internal int Crossings => crossed.Count;
        internal int RetriedCheckpoints { get; private set; }

        internal void Bind(LevelManager manager, string name)
        {
            level = manager;
            body = manager.Raft.Body;
            caseName = name;
            solidMask = (1 << GameLayers.Environment) | (1 << GameLayers.Hazard);
        }

        private void FixedUpdate()
        {
            if (level == null || level.State != LevelState.Running)
            {
                hasPrevious = false;
                return;
            }

            Vector3 current = body.position;
            if (hasPrevious)
                CheckSegment(current);
            previous = current;
            hasPrevious = true;
        }

        private void CheckSegment(Vector3 end)
        {
            Vector3 delta = end - previous;
            float distance = delta.magnitude;
            if (distance < MinimumCrossing || distance > MaxStep)
                return;

            Vector3 direction = delta / distance;
            int count = Physics.RaycastNonAlloc(previous, direction, hits, distance, solidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                var collider = hit.collider;
                if (collider.attachedRigidbody == body || crossed.Contains(collider))
                    continue;
                // Ambos extremos deben quedar fuera del sólido. Un roce en una esquina puede dar un tramo fino.
                if (!collider.Raycast(new Ray(end, -direction), out var reverse, distance) ||
                    distance - hit.distance - reverse.distance < MinimumCrossing)
                    continue;
                crossed.Add(collider);
                Capture("cruce-" + Crossings);
                Debug.Log($"M9-09 {caseName} cruce candidato en {collider.name} ({hit.point:F2}) a {body.velocity.magnitude:F1} m/s");
            }
        }

        internal void OnRespawn(int checkpoint)
        {
            hasPrevious = false;
            retries.TryGetValue(checkpoint, out int count);
            retries[checkpoint] = ++count;
            if (count != RepeatedRespawn)
                return;
            RetriedCheckpoints++;
            Capture("reaparicion-" + checkpoint);
            Debug.Log($"M9-09 {caseName} tres reapariciones desde el checkpoint {checkpoint}, última en {body.position:F2}");
        }

        internal void Capture(string evidence) =>
            ScreenCapture.CaptureScreenshot(Path.Combine(Folder, $"{caseName}-{evidence}.png"));

        internal void WriteResult(float finish, int falls, int respawns, float speed)
        {
            string output = Path.Combine(Folder, "recorridos.csv");
            if (!File.Exists(output))
                File.WriteAllText(output, "caso,tiempo_meta_s,caidas,respawns,vmax_ms,cruces_candidatos,checkpoints_con_3_respawns\n");
            File.AppendAllText(output, string.Format(CultureInfo.InvariantCulture, "{0},{1:F1},{2},{3},{4:F1},{5},{6}\n",
                caseName, finish, falls, respawns, speed, Crossings, RetriedCheckpoints));
        }
    }
}
