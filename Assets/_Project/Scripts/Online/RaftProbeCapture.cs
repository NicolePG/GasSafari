using System;
using System.IO;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed class RaftProbeCapture : IDisposable
    {
        private readonly StreamWriter output;
        private float nextSample;
        private float nextFlush;

        public RaftProbeCapture(bool host, string captureDirectory = null)
        {
            string directory = captureDirectory ?? (Application.isEditor
                ? Path.GetFullPath("Builds/M8-02")
                : Path.GetDirectoryName(Application.dataPath));
            Directory.CreateDirectory(directory);
            output = new StreamWriter(Path.Combine(directory, host ? "balsa-anfitrion.csv" : "balsa-invitado.csv"));
            output.WriteLine("utcTicks,connection,x,y,z,mask,sinking,kinematic,remoteThrust,speed");
        }

        public void Sample(int connection, NetworkRaft raft, bool remoteThrust)
        {
            float now = Time.realtimeSinceStartup;
            if (now < nextSample)
                return;
            nextSample = now + 1f / 60f;
            Vector3 position = raft.transform.position;
            output.WriteLine(FormattableString.Invariant(
                $"{DateTime.UtcNow.Ticks},{connection},{position.x:R},{position.y:R},{position.z:R},{raft.Chambers.IntactMask},{raft.Chambers.IsSinking},{raft.Raft.Body.isKinematic},{remoteThrust},{raft.Velocity.magnitude:R}"));
            if (now >= nextFlush)
            {
                nextFlush = now + 1f;
                Flush();
            }
        }

        public void Flush() => output.Flush();
        public void Dispose() => output.Dispose();
    }
}
