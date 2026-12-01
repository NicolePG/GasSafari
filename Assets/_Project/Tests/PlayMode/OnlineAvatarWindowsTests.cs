#if UNITY_EDITOR_WIN
using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class OnlineAvatarWindowsTests
    {
        [UnityTest, Explicit("Requires the current Windows raft probe in Builds/PV-58-Raft."), Timeout(310000)]
        public IEnumerator EditorAndBuildExerciseAllFiveCharacters()
        {
            const string scene = "Assets/_Project/Scenes/Pruebas/TEST_Online_Raft.unity";
            string exe = Path.GetFullPath("Builds/PV-58-Raft/GasSafari.exe");
            Assert.That(File.Exists(exe), Is.True, exe);
            string run = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            var failures = new List<string>();
            foreach (var pair in new[] { ("Alex", "Marty", 25), ("Melman", "Gloria", 75), ("Julien", "Alex", 150) })
            {
                string name = $"{pair.Item1}-{pair.Item2}-{pair.Item3}";
                string folder = Path.GetFullPath(Path.Combine("Builds", "M8-03-Mediciones", run, name));
                Directory.CreateDirectory(folder);
                RaftNetworkProbe.TrialAvatarCharacter = pair.Item1;
                RaftNetworkProbe.TrialDelayMs = pair.Item3;
                RaftNetworkProbe.TrialPort = (ushort)(18500 + pair.Item3);
                RaftNetworkProbe.TrialCaptureDirectory = folder;
                RaftNetworkProbe probe = null;
                Process guest = null;
                try
                {
                    yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
                    probe = Object.FindFirstObjectByType<RaftNetworkProbe>();
                    Assert.IsNotNull(probe);
                    guest = Process.Start(new ProcessStartInfo(exe)
                    {
                        UseShellExecute = false,
                        Arguments = $"-avatarTrial -avatarCharacter {pair.Item2} " +
                            $"-raftTrial {RaftNetworkProbe.TrialPort} \"{folder}\" despues -screen-fullscreen 0 " +
                            $"-screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "invitado.log")}\""
                    });
                    yield return OnlineStoryProbe.WaitUntil(() => probe.ConnectionNumber != 0 || guest.HasExited,
                        Time.realtimeSinceStartup + 23f);
                    Assert.That(probe.ConnectionNumber, Is.EqualTo(1), name);
                    yield return new WaitForSecondsRealtime(66f);
                    var manager = probe.GetComponent<NetworkManager>();
                    manager.Shutdown();
                    yield return OnlineStoryProbe.WaitUntil(() => !manager.IsListening, Time.realtimeSinceStartup + 5f);
                    if (!guest.HasExited)
                        guest.CloseMainWindow();
                    yield return OnlineStoryProbe.WaitUntil(() => guest.HasExited, Time.realtimeSinceStartup + 5f);
                    Assert.That(guest.HasExited, Is.True, name);
                }
                finally
                {
                    RaftNetworkProbe.TrialAvatarCharacter = null;
                    RaftNetworkProbe.TrialDelayMs = null;
                    RaftNetworkProbe.TrialCaptureDirectory = null;
                    if (guest != null)
                    {
                        if (!guest.HasExited)
                            guest.CloseMainWindow();
                        guest.Dispose();
                    }
                    if (probe != null)
                        Object.Destroy(probe.gameObject);
                }
                yield return null;

                var lines = new List<string>();
                var hostTimes = Summarize(folder, "anfitrion", lines, failures);
                var guestTimes = Summarize(folder, "invitado", lines, failures);
                double common = (Math.Min(hostTimes.End, guestTimes.End) - Math.Max(hostTimes.Start, guestTimes.Start)) /
                    (double)TimeSpan.TicksPerSecond;
                lines.Add(FormattableString.Invariant($"{common:F2} s en común"));
                if (common < 60)
                    failures.Add(name + " menos de 60 s con los dos avatares");
                CompareSupers(folder, name, lines, failures);
                File.WriteAllLines(Path.Combine(folder, "resultado.txt"), lines);
                TestContext.WriteLine(name + " " + string.Join(" | ", lines));
            }
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        private static void CompareSupers(string folder, string name, List<string> report, List<string> failures)
        {
            var host = ReadSuperEvents(folder, "anfitrion");
            var guest = ReadSuperEvents(folder, "invitado");
            if (host.Length == 0 || host.Length != guest.Length)
            {
                failures.Add($"{name}: Súper Pedos del anfitrión {host.Length} y del invitado {guest.Length}.");
                return;
            }

            if (!host.Any(item => item.Power < 1f) || !host.Any(item => item.Power >= 1f))
                failures.Add($"{name}: faltó comparar potencia con una y con dos pulsaciones.");
            if (!host.Select(item => item.Power).SequenceEqual(guest.Select(item => item.Power)))
                failures.Add($"{name}: potencias distintas entre instancias.");

            double maxOffsetMs = host.Zip(guest, (a, b) => Math.Abs(a.Utc - b.Utc) / (double)TimeSpan.TicksPerMillisecond).Max();
            report.Add(FormattableString.Invariant(
                $"{host.Length} Súper Pedos, potencia {host.Min(item => item.Power):P0} a {host.Max(item => item.Power):P0}, máximo {maxOffsetMs:F1} ms"));
            if (maxOffsetMs > 300d)
                failures.Add(FormattableString.Invariant($"{name}: desfase máximo {maxOffsetMs:F1} ms."));
        }

        private static (long Utc, float Power)[] ReadSuperEvents(string folder, string role)
        {
            string path = Path.Combine(folder, $"super-{role}.csv");
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file);
            reader.ReadLine();
            var events = new List<(long Utc, float Power)>();
            while (reader.ReadLine() is string line)
            {
                var fields = line.Split(',');
                events.Add((long.Parse(fields[0], CultureInfo.InvariantCulture), float.Parse(fields[1], CultureInfo.InvariantCulture)));
            }
            return events.ToArray();
        }

        private static (long Start, long End) Summarize(string folder, string role, List<string> report, List<string> failures)
        {
            string path = Path.Combine(folder, $"avatares-{role}.csv");
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file);
            var columns = reader.ReadLine().Split(',');
            var data = new List<string[]>();
            while (reader.ReadLine() is string line)
                data.Add(line.Split(','));
            Assert.That(data, Is.Not.Empty, path);
            var last = data[data.Count - 1];
            bool Yes(string field) => bool.Parse(last[Array.IndexOf(columns, field)]);
            double Num(string value) => double.Parse(value, CultureInfo.InvariantCulture);
            double Peak(string field) => data.Max(sample => Num(sample[Array.IndexOf(columns, field)]));
            void Check(bool ok, string label)
            {
                report.Add($"{role} {label}={ok}");
                if (!ok)
                    failures.Add(Path.GetFileName(folder) + " " + role + " " + label);
            }

            for (int seat = 0; seat < 2; seat++)
            {
                Check(Peak("abilities" + seat) > 0, "habilidad " + seat);
                Check(Yes("abilityAnim" + seat), "animación de habilidad " + seat);
                Check(Yes("abilityAudio" + seat), "sonido de habilidad " + seat);
                Check(Yes("fartAnim" + seat), "animación de pedo " + seat);
            }
            Check(Peak("activeFartAudio") > 0 && Peak("audioPeak") > 0, "audio de pedo");
            Check(Peak("activeFartVfx") > 0, "partículas de pedo");
            if (Path.GetFileName(folder).Contains("Marty"))
                Check(Yes("gallopTrail"), "estela de Galope");
            Check(Peak("super") > 0 && Peak("power") >= 1, "Súper Pedo");
            Check(Yes("raftKinematic") == (role == "invitado"), "autoridad de la balsa");
            return (long.Parse(data[0][0], CultureInfo.InvariantCulture), long.Parse(last[0], CultureInfo.InvariantCulture));
        }
    }
}
#endif
