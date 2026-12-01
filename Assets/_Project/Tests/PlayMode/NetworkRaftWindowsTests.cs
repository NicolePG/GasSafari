#if UNITY_EDITOR_WIN
using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using GasSafari.Online;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GasSafari.Tests
{
    public sealed class NetworkRaftWindowsTests
    {
        private const string Scene = "Assets/_Project/Scenes/Pruebas/TEST_Online_Raft.unity";
        private const string HostCsv = "balsa-anfitrion.csv";
        private const string GuestCsv = "balsa-invitado.csv";

        [UnityTest, Explicit("Requires the Windows raft probe in Builds/PV-52-Raft."), Timeout(300000)]
        public IEnumerator MeasureBefore() => Measure("antes", false, 17700);

        [UnityTest, Explicit("Requires the Windows raft probe in Builds/PV-52-Raft."), Timeout(300000)]
        public IEnumerator MeasureAfter() => Measure("rapida", true, 18000);

        [UnityTest, Explicit("Requires the Windows raft probe in Builds/PV-52-Raft."), Timeout(120000)]
        public IEnumerator MeasureBaselineAt75Ms() => Measure("antes", false, 17700, 75);

        [UnityTest, Explicit("Requires the Windows raft probe in Builds/PV-52-Raft."), Timeout(120000)]
        public IEnumerator MeasureFastAt75Ms() => Measure("rapida", true, 18000, 75);

        internal static void MeasureStory(string folder)
        {
            var host = ReadSamples(Path.Combine(folder, "host.csv"), 0, story: true);
            var guest = ReadSamples(Path.Combine(folder, "guest.csv"), 0, story: true);
            var metrics = Compare(host, guest, RaftNetworkProbe.FastTrialTickRate);
            var summary = FormattableString.Invariant(
                $"W1-1 · 75 ms · 2 % · 60 s · retraso {metrics.DelayMs} ms · RMS alineado {metrics.Rms:F3} m · saltos {metrics.Jumps} · corrección máxima {metrics.MaxCorrection:F3} m");
            File.WriteAllText(Path.Combine(folder, "medicion.txt"), summary);
            TestContext.WriteLine(summary);
            Assert.That(host.All(sample => !sample.Kinematic) && guest.All(sample => sample.Kinematic), Is.True);
        }

        private static IEnumerator Measure(string phase, bool applyTarget, int firstPort, int? delayMs = null)
        {
            var exe = Path.GetFullPath("Builds/PV-52-Raft/GasSafari.exe");
            Assert.IsTrue(File.Exists(exe), exe);
            string results = Path.Combine("Builds", "PV-52-Raft-Mediciones", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"), phase);
            bool metTarget = false;
            bool checkedAuthority = true;
            foreach (int delay in delayMs.HasValue ? new[] { delayMs.Value } : new[] { 25, 75, 150 })
            {
                string folder = Path.GetFullPath(Path.Combine(results, delay.ToString(CultureInfo.InvariantCulture)));
                Directory.CreateDirectory(folder);
                string hostCsv = Path.Combine(folder, HostCsv);
                string guestCsv = Path.Combine(folder, GuestCsv);
                var captureStartedUtc = DateTime.UtcNow.Ticks;
                RaftNetworkProbe.TrialDelayMs = delay;
                RaftNetworkProbe.TrialCaptureDirectory = folder;
                RaftNetworkProbe.TrialPort = (ushort)(firstPort + delay);
                RaftNetworkProbe.TrialFastTiming = applyTarget;
                RaftNetworkProbe probe = null;
                NetworkManager manager = null;
                Process guest = null;
                try
                {
                    yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene, new LoadSceneParameters(LoadSceneMode.Single));
                    probe = Object.FindFirstObjectByType<RaftNetworkProbe>();
                    Assert.IsNotNull(probe);
                    manager = probe.GetComponent<NetworkManager>();
                    guest = Process.Start(new ProcessStartInfo(exe)
                    {
                        UseShellExecute = false,
                        Arguments = "-raftOnly -screen-fullscreen 0 -screen-width 960 -screen-height 540 " +
                            $"-raftTrial {RaftNetworkProbe.TrialPort} \"{folder}\" {phase} " +
                            $"-logFile \"{Path.Combine(folder, "invitado.log")}\""
                    });
                    float deadline = Time.realtimeSinceStartup + 20f;
                    yield return OnlineStoryProbe.WaitUntil(() => probe.ConnectionNumber == 1 || guest.HasExited, deadline);
                    Assert.That(probe.ConnectionNumber, Is.EqualTo(1), $"{delay} ms: primera conexión");
                    yield return new WaitForSecondsRealtime(63f);
                    probe.DisconnectTrialGuest();
                    yield return OnlineStoryProbe.WaitUntil(() => probe.ConnectionNumber == 2 || guest.HasExited,
                        Time.realtimeSinceStartup + 7f);
                    Assert.That(probe.ConnectionNumber, Is.EqualTo(2), $"{delay} ms: reconexión");
                    yield return new WaitForSecondsRealtime(5f);
                    manager.Shutdown();
                    yield return OnlineStoryProbe.WaitUntil(() => !manager.IsListening, Time.realtimeSinceStartup + 5f);
                    Assert.That(manager.IsListening, Is.False);
                    Assert.That(guest.CloseMainWindow(), Is.True, "El build debe cerrar su captura");
                    yield return OnlineStoryProbe.WaitUntil(() => guest.HasExited, Time.realtimeSinceStartup + 5f);
                    Assert.That(guest.HasExited, Is.True);
                }
                finally
                {
                    RaftNetworkProbe.TrialDelayMs = null;
                    RaftNetworkProbe.TrialCaptureDirectory = null;
                    RaftNetworkProbe.TrialFastTiming = false;
                    if (guest != null)
                    {
                        if (!guest.HasExited)
                            guest.CloseMainWindow();
                        guest.Dispose();
                    }
                    if (probe != null)
                    {
                        if (manager != null && manager.IsListening)
                            manager.Shutdown();
                        probe.gameObject.SetActive(false);
                        Object.Destroy(probe.gameObject);
                    }
                }
                yield return null;

                var host = ReadSamples(hostCsv, captureStartedUtc);
                var replica = ReadSamples(guestCsv, captureStartedUtc);
                var metrics = Compare(host, replica, applyTarget ? RaftNetworkProbe.FastTrialTickRate : RaftNetworkProbe.BaselineTickRate);
                bool authority = CheckAuthority(host, replica);
                checkedAuthority &= authority;
                string summary = FormattableString.Invariant(
                    $"{delay} ms · 2 % · 60 s · retraso {metrics.DelayMs} ms · RMS alineado {metrics.Rms:F3} m · saltos {metrics.Jumps} · corrección máxima {metrics.MaxCorrection:F3} m · cámaras, autoridad y reconexión: {authority}");
                File.WriteAllText(Path.Combine(folder, "medicion.txt"), summary);
                TestContext.WriteLine(summary);
                if (delay == 75)
                    metTarget = metrics.DelayMs < 150 && metrics.Jumps == 0;
            }
            if (applyTarget && !delayMs.HasValue)
                Assert.That(metTarget, Is.True, "A 75 ms se requieren menos de 150 ms de presentación y cero correcciones mayores a 0,5 m.");
            Assert.That(checkedAuthority, Is.True, "El invitado debe recibir cámaras y reconexión y seguir cinemático.");
        }

        private static bool CheckAuthority(Sample[] host, Sample[] guest)
        {
            var replica = guest.Where(sample => sample.Connection == 1).ToArray();
            return host.Any(sample => sample.Connection == 2 && !sample.Kinematic) &&
                guest.Any(sample => sample.Connection == 2 && sample.Kinematic) &&
                host.All(sample => !sample.Kinematic) && guest.All(sample => sample.Kinematic) &&
                host.Any(sample => sample.Connection == 1 && sample.RemoteThrust) &&
                replica.Any(sample => sample.Mask == 14) && replica.Any(sample => sample.Sinking) &&
                replica.Any(sample => sample.Utc - replica[0].Utc >= 40 * TimeSpan.TicksPerSecond &&
                    sample.Mask == 15 && !sample.Sinking);
        }

        private static Sample[] ReadSamples(string path, long captureStartedUtc, bool story = false)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file);
            reader.ReadLine();
            var samples = new System.Collections.Generic.List<Sample>();
            while (reader.ReadLine() is string row)
            {
                var sample = new Sample(row.Split(','), story);
                if (sample.Utc >= captureStartedUtc)
                    samples.Add(sample);
            }
            return samples.ToArray();
        }

        private static (int DelayMs, double Rms, int Jumps, float MaxCorrection) Compare(Sample[] host, Sample[] guest, uint tickRate)
        {
            var authority = host.Where(sample => sample.Connection == 1).ToArray();
            var replica = guest.Where(sample => sample.Connection == 1).ToArray();
            Assert.That(authority, Is.Not.Empty);
            Assert.That(replica, Is.Not.Empty);
            long start = Math.Max(authority[0].Utc, replica[0].Utc) + TimeSpan.TicksPerSecond;
            long end = start + 60 * TimeSpan.TicksPerSecond;
            Assert.That(authority[^1].Utc, Is.GreaterThanOrEqualTo(end));
            Assert.That(replica[^1].Utc, Is.GreaterThanOrEqualTo(end));
            var displayed = replica.Where(sample => sample.Utc >= start && sample.Utc <= end).ToArray();
            Assert.That(displayed.Length, Is.GreaterThan(1));
            int delayMs = 0;
            double bestSquaredError = double.PositiveInfinity;
            for (int candidateMs = 0; candidateMs <= 600; candidateMs++)
            {
                long offset = candidateMs * TimeSpan.TicksPerMillisecond;
                int referenceIndex = 0;
                double squaredError = 0;
                foreach (var sample in displayed)
                    squaredError += (sample.Position - PositionAt(authority, sample.Utc - offset, ref referenceIndex)).sqrMagnitude;
                if (squaredError < bestSquaredError)
                {
                    bestSquaredError = squaredError;
                    delayMs = candidateMs;
                }
            }

            long delay = delayMs * TimeSpan.TicksPerMillisecond;
            int hostIndex = 0;
            int guestIndex = 0;
            int jumps = 0;
            float maxCorrection = 0f;
            Vector3 previousError = PositionAt(replica, start, ref guestIndex) - PositionAt(authority, start - delay, ref hostIndex);
            long tickDuration = TimeSpan.TicksPerSecond / tickRate;
            for (long tick = 1; tick <= 60 * tickRate; tick++)
            {
                long time = start + tick * tickDuration;
                Vector3 error = PositionAt(replica, time, ref guestIndex) - PositionAt(authority, time - delay, ref hostIndex);
                float correction = (error - previousError).magnitude;
                maxCorrection = Mathf.Max(maxCorrection, correction);
                if (correction > 0.5f)
                    jumps++;
                previousError = error;
            }
            return (delayMs, Math.Sqrt(bestSquaredError / displayed.Length), jumps, maxCorrection);
        }

        private static Vector3 PositionAt(Sample[] samples, long time, ref int index)
        {
            while (index + 1 < samples.Length - 1 && samples[index + 1].Utc < time)
                index++;
            var a = samples[index];
            var b = samples[index + 1];
            if (b.Utc <= a.Utc)
                return b.Position;
            float fraction = (float)((time - a.Utc) / (double)(b.Utc - a.Utc));
            return Vector3.Lerp(a.Position, b.Position, fraction);
        }

        private readonly struct Sample
        {
            public readonly long Utc;
            public readonly int Connection;
            public readonly Vector3 Position;
            public readonly int Mask;
            public readonly bool Sinking;
            public readonly bool Kinematic;
            public readonly bool RemoteThrust;

            public Sample(string[] columns, bool story)
            {
                Utc = long.Parse(columns[0], CultureInfo.InvariantCulture);
                if (story)
                {
                    Connection = 1;
                    Position = new Vector3(ReadFloat(columns[1]), ReadFloat(columns[2]), ReadFloat(columns[3]));
                    Kinematic = bool.Parse(columns[4]);
                    Mask = 0;
                    Sinking = false;
                    RemoteThrust = false;
                    return;
                }
                Connection = int.Parse(columns[1], CultureInfo.InvariantCulture);
                Position = new Vector3(ReadFloat(columns[2]), ReadFloat(columns[3]), ReadFloat(columns[4]));
                Mask = int.Parse(columns[5], CultureInfo.InvariantCulture);
                Sinking = bool.Parse(columns[6]);
                Kinematic = bool.Parse(columns[7]);
                RemoteThrust = bool.Parse(columns[8]);
            }

            private static float ReadFloat(string value) => float.Parse(value, CultureInfo.InvariantCulture);
        }
    }
}
#endif
