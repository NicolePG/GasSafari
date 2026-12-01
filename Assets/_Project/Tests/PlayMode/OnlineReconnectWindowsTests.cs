#if UNITY_EDITOR_WIN
using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using GasSafari.Bots;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Online;
using GasSafari.Save;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GasSafari.Tests
{
    public sealed class OnlineReconnectWindowsTests
    {
        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(240000)]
        public IEnumerator GuestReclaimsTheSameAvatarAndSeesTheHostLossNotice() => Run(false);

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(860000)]
        public IEnumerator TenMinutesAcrossTwoWorldsWithAReconnect() => Run(true);

        private static IEnumerator Run(bool soak)
        {
            string root = Path.GetFullPath(OnlineStoryWindowsTests.DevelopmentBuildDirectory);
            string exe = Path.Combine(root, "GasSafari.exe");
            Assert.That(File.Exists(exe), Is.True, exe);
            string folder = Path.Combine(root, (soak ? "qa-" : "rejoin-") + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            Process guest = null;
            NetSession session = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("01_Titulo");
                yield return Wait(() => Services.IsReady && MenuApp.Current?.Top != null, 20f);
                Services.Progression.Initialize(new SaveSystem(Path.Combine(folder, "host-save.json")));
                OnlineStoryProbe.ShowRoom();
                session = NetSession.GetOrCreate();
                yield return Wait(() => !session.IsBusy, 20f);
                if (session.RoomCode != null)
                {
                    var previous = session.LeaveAsync();
                    yield return Wait(() => previous.IsCompleted, 20f);
                }
                OnlineReconnectProbe.SetDelay(session, soak ? 75 : 0);
                var creating = session.CreateAsync();
                yield return Wait(() => creating.IsCompleted, 30f);
                Assert.That(session.RoomCode, Is.Not.Null.And.Not.Empty, session.StatusKey);
                OnlineStoryProbe.Click("ChooseCharacter");
                guest = Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    Arguments = $"-gasSafariProfile online-reconnect {OnlineStoryProbe.ReconnectArgument} " +
                        $"{OnlineStoryProbe.GuestArgument} {session.RoomCode} \"{folder}\" " +
                        $"-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "guest.log")}\""
                });
                bool GuestReady() => CanClick("Start") &&
                    GameObject.Find("Player1")?.GetComponent<LocalizedText>()?.Label?.text.Contains("Marty") == true;
                yield return Wait(() => GuestReady() || guest.HasExited, 55f);
                Assert.That(GuestReady(), Is.True, ReadReport(folder, "guest.outcome"));
                OnlineStoryProbe.Click("Start");
                yield return Wait(() => IsRunning("W1-1"), 45f);
                Assert.That(IsRunning("W1-1"), Is.True);
                float startedAt = Time.realtimeSinceStartup;
                var level = LevelManager.Current;
                var crew = level.Raft.GetComponent<NetworkCrew>();
                var avatar = crew.GetAvatar(1);
                Assert.That(avatar, Is.Not.Null);
                if (soak)
                    OnlineReconnectProbe.DriveHost(crew.GetAvatar(0));
                int puffsFromGuest = 0;
                avatar.GetComponent<FartThruster>().Farted += (type, impulse, strength) =>
                {
                    if (type == FartType.Puff && (!avatar.TryGetComponent<BotBrain>(out var bot) || !bot.enabled))
                        puffsFromGuest++;
                };
                yield return Wait(() => puffsFromGuest > 0 && File.Exists(Path.Combine(folder, "W1-1.initial")), 15f);
                Assert.That(puffsFromGuest, Is.Positive, "Comando de invitado antes de desconectar.");
                string initial = ReadReport(folder, "W1-1.initial");
                Assert.That(initial, Is.Not.Empty);
                if (soak)
                    yield return new WaitForSecondsRealtime(30f);
                File.WriteAllText(Path.Combine(folder, "reconnect.request"), "leave");
                yield return Wait(() => avatar.TryGetComponent<BotBrain>(out var bot) && bot.enabled &&
                    File.Exists(Path.Combine(folder, "reconnect.offline")), 25f);
                Assert.That(avatar.TryGetComponent<BotBrain>(out var replacement) && replacement.enabled && replacement.Source != null, Is.True);
                Assert.That(crew.GetAvatar(1), Is.SameAs(avatar));
                float takeoverTime = level.Timer.Total;
                yield return new WaitForSecondsRealtime(5f);
                Assert.That(level.Timer.Total, Is.GreaterThan(takeoverTime));
                Assert.That(level.State, Is.EqualTo(LevelState.Running));
                int beforeResume = puffsFromGuest;
                File.WriteAllText(Path.Combine(folder, "reconnect.allow"), "join");
                yield return Wait(() => puffsFromGuest > beforeResume && File.Exists(Path.Combine(folder, "W1-1.resumed")), 50f);
                Assert.That(puffsFromGuest, Is.GreaterThan(beforeResume), ReadReport(folder, "reconnect.join"));
                Assert.That(crew.GetAvatar(1), Is.SameAs(avatar));
                Assert.That(replacement.enabled, Is.False);
                Assert.That(ReadReport(folder, "W1-1.resumed"), Is.EqualTo(initial));
                Assert.That(level.Timer.Total, Is.GreaterThan(takeoverTime));
                TestContext.WriteLine($"El invitado volvió al mismo animal y cupo: {initial}. El reloj avanzó de {takeoverTime:F2} a {level.Timer.Total:F2} s.");

                if (soak)
                    yield return MeasureSession(startedAt, session, guest, folder);

                var closing = session.LeaveAsync();
                yield return Wait(() => closing.IsCompleted, 25f);
                string notice = Path.Combine(folder, "reconnect.host-loss");
                yield return Wait(() => File.Exists(notice) || guest.HasExited, 35f);
                Assert.That(ReadReport(folder, "reconnect.host-loss"), Is.EqualTo("True"));
                Assert.That(ReadReport(folder, "guest.errors"), Is.Empty);
            }
            finally
            {
                if (session != null && session.RoomCode != null)
                    _ = session.LeaveAsync();
                if (guest != null)
                {
                    if (!guest.HasExited)
                        guest.CloseMainWindow();
                    guest.Dispose();
                }
            }
        }

        private static IEnumerator MeasureSession(float start, NetSession session, Process guest, string folder)
        {
            using var output = new StreamWriter(Path.Combine(folder, "memory.csv")) { AutoFlush = true };
            output.WriteLine("seconds,level,hostUnityReservedMiB,guestUnityReservedMiB");
            float nextSample = Time.realtimeSinceStartup;
            bool secondWorld = false;
            double hostBaseline = 0, guestBaseline = 0, hostLast = 0, guestLast = 0;
            while (Time.realtimeSinceStartup - start < 600f)
            {
                var level = LevelManager.Current;
                float elapsed = Time.realtimeSinceStartup - start;
                if (level != null && (elapsed >= 300f || level.State >= LevelState.Finished) && !secondWorld)
                {
                    if (level.State < LevelState.Finished)
                        level.EndRun();
                    yield return Wait(() => CanClick("Next"), 20f);
                    Assert.That(CanClick("Next"), Is.True);
                    OnlineStoryProbe.Click("Next");
                    yield return Wait(() => CanClick("Start"), 35f);
                    Assert.That(OnlineHazardProbe.Select(session, "W2-1"), Is.True);
                    OnlineStoryProbe.Click("Start");
                    yield return Wait(() => IsRunning("W2-1") && File.Exists(Path.Combine(folder, "W2-1.resumed")), 40f);
                    Assert.That(IsRunning("W2-1"), Is.True);
                    Assert.That(ReadReport(folder, "W2-1.resumed"), Is.Not.Empty);
                    secondWorld = true;
                    nextSample = Time.realtimeSinceStartup + 45f;
                }
                var current = LevelManager.Current;
                if (Time.realtimeSinceStartup >= nextSample && current != null &&
                    TryReadGuestMemory(folder, current.Data.id, out double guestReservedMiB))
                {
                    Assert.That(guest.HasExited, Is.False);
                    nextSample += 15f;
                    hostLast = Profiler.GetTotalReservedMemoryLong() / 1048576d;
                    guestLast = guestReservedMiB;
                    output.WriteLine(FormattableString.Invariant($"{elapsed:F1},{current.Data.id},{hostLast:F1},{guestLast:F1}"));
                    if (secondWorld && hostBaseline == 0)
                    {
                        hostBaseline = hostLast;
                        guestBaseline = guestLast;
                    }
                }
                yield return null;
            }
            Assert.That(secondWorld && hostBaseline > 0 && guestBaseline > 0, Is.True);
            Assert.That(hostLast - hostBaseline, Is.LessThan(Math.Max(128d, hostBaseline * 0.20d)), "Memoria reservada de Unity en el editor.");
            Assert.That(guestLast - guestBaseline, Is.LessThan(Math.Max(128d, guestBaseline * 0.20d)), "Memoria reservada de Unity en el build.");
            TestContext.WriteLine($"600 s · memoria W2-1 editor {hostBaseline:F1} → {hostLast:F1} MiB · build {guestBaseline:F1} → {guestLast:F1} MiB.");
        }

        private static bool TryReadGuestMemory(string folder, string levelId, out double reservedMiB)
        {
            reservedMiB = 0d;
            string report = ReadReport(folder, "guest-unity-memory.csv");
            var lines = report.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0)
                return false;
            var fields = lines[^1].Split(',');
            return fields.Length == 2 && fields[0] == levelId &&
                double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out reservedMiB) && reservedMiB > 0d;
        }

        private static IEnumerator Wait(Func<bool> condition, float seconds) =>
            OnlineStoryProbe.WaitUntil(condition, Time.realtimeSinceStartup + seconds);

        private static bool CanClick(string name) => GameObject.Find(name)?.GetComponent<Button>()?.interactable == true;
        private static bool IsRunning(string id) => LevelManager.Current is LevelManager level &&
            level.Data.id == id && level.State == LevelState.Running && level.Raft != null;
        private static string ReadReport(string folder, string name)
        {
            string path = Path.Combine(folder, name);
            if (!File.Exists(path))
                return string.Empty;
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file);
            return reader.ReadToEnd();
        }
    }
}
#endif
