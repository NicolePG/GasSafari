#if UNITY_EDITOR_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Online;
using GasSafari.Save;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public sealed class OnlineHazardWindowsTests
    {
        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(410000)]
        public IEnumerator GuestReceivesFeedbackInEveryWorld() => Run(false);

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(310000)]
        public IEnumerator GuestSeesEveryDamDoorInThreeConsecutiveRounds() => Run(true);

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(480000)]
        public IEnumerator EditorAndBuildCaptureFiveMinutesInW1_1AndW5_4() => Run(false, visual: true);

        private static IEnumerator Run(bool gatesOnly, bool visual = false)
        {
            string root = Path.GetFullPath(OnlineStoryWindowsTests.DevelopmentBuildDirectory);
            string exe = Path.Combine(root, "GasSafari.exe");
            Assert.That(File.Exists(exe), Is.True, exe);
            string folder = Path.Combine(root, (visual ? "qa-visual-" : "hazards-") + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            Process guest = null;
            NetSession session = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("01_Titulo");
                yield return Wait(() => Services.IsReady && MenuApp.Current?.Top != null, 25f);
                Services.Progression.Initialize(new SaveSystem(Path.Combine(folder, "host-save.json")));
                OnlineStoryProbe.ShowRoom();
                session = NetSession.GetOrCreate();
                if (visual)
                    OnlineReconnectProbe.SetDelay(session, 75);
                var creating = OnlineStoryProbe.OpenTestRoom(session, relayOnly: false);
                yield return Wait(() => creating.IsCompleted, 30f);
                Assert.That(session.RoomCode, Is.Not.Null.And.Not.Empty, session.StatusKey);
                OnlineStoryProbe.Click("ChooseCharacter");
                string argument = visual ? OnlineStoryProbe.VisualArgument :
                    gatesOnly ? OnlineStoryProbe.DamGateArgument : OnlineStoryProbe.HazardArgument;
                guest = Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    Arguments = $"-gasSafariProfile online-hazards {argument} " +
                        $"{OnlineStoryProbe.GuestArgument} {session.RoomCode} \"{folder}\" " +
                        $"-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "guest.log")}\""
                });
                bool GuestIsReady() => CanStart() &&
                    GameObject.Find("Player1")?.GetComponent<LocalizedText>()?.Label?.text.Contains("Marty") == true;
                yield return Wait(() => GuestIsReady() || guest.HasExited, 55f);
                Assert.That(GuestIsReady(), Is.True,
                    File.Exists(Path.Combine(folder, "guest.outcome"))
                        ? File.ReadAllText(Path.Combine(folder, "guest.outcome")) : session.StatusKey);
                var feedbackFailures = new List<string>();
                var levels = visual ? OnlineVisualProbe.Levels : gatesOnly ? OnlineHazardProbe.DamGateRounds : OnlineHazardProbe.Levels;
                for (int i = 0; i < levels.Length; i++)
                {
                    string id = levels[i];
                    string reportName = OnlineHazardProbe.ReportName(gatesOnly, id, i);
                    Assert.That(OnlineHazardProbe.Select(session, id), Is.True, id);
                    OnlineStoryProbe.Click("Start");
                    string ready = Path.Combine(folder, reportName + ".ready");
                    yield return Wait(() => File.Exists(ready), 45f);
                    Assert.That(File.Exists(ready), Is.True, id + ": el invitado no llegó al nivel");
                    var level = LevelManager.Current;
                    Assert.That(level?.Data.id, Is.EqualTo(id));
                    if (visual)
                        yield return RecordVisualRound(level, folder, feedbackFailures);
                    else
                        yield return RecordHazards(level, folder, reportName, feedbackFailures);

                    if (level.State < LevelState.Finished)
                        level.EndRun();
                    yield return Wait(() => GameObject.Find("Next")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true, 20f);
                    OnlineStoryProbe.Click("Next");
                    yield return Wait(CanStart, 25f);
                    Assert.That(CanStart(), Is.True, id + ": regreso a la sala");
                }
                Assert.That(feedbackFailures, Is.Empty, string.Join("\n", feedbackFailures));
            }
            finally
            {
                if (session != null)
                    _ = session.LeaveAsync();
                if (guest != null)
                {
                    if (!guest.HasExited)
                        guest.CloseMainWindow();
                    guest.Dispose();
                }
            }
        }

        private static IEnumerator RecordVisualRound(LevelManager level, string folder, List<string> failures)
        {
            string id = level.Data.id;
            yield return OnlineVisualProbe.Observe(level, folder, host: true);
            yield return Wait(() => File.Exists(Path.Combine(folder, id + "-guest.result")), 8f);
            foreach (string role in new[] { "host", "guest" })
            {
                string key = id + "-" + role;
                string path = Path.Combine(folder, key + ".result");
                Assert.That(File.Exists(path), Is.True, key + ": falta el reporte");
                string report = ReadGuestFile(path);
                TestContext.WriteLine(key + " " + report);
                var duration = report.Split(';')[0].Substring("seconds=".Length);
                bool timed = double.TryParse(duration, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double seconds) && seconds >= OnlineVisualProbe.SecondsPerLevel;
                bool effects = report.Contains("fart=True;roar=True;gallop=True;hazardVisual=True;hazardSound=True;");
                bool closingSound = id != "W5-4" || report.Contains("gateClose=True;");
                string hazard = id == "W1-1" ? "fuente" : "compuerta";
                bool captured = Array.TrueForAll(new[] { "pedo", "galope", hazard },
                    effect => File.Exists(Path.Combine(folder, key + "-" + effect + ".png")));
                if (!timed || !effects || !closingSound || !captured || !report.EndsWith("errors=0"))
                    failures.Add(key + " " + report);
            }
        }

        private static IEnumerator RecordHazards(LevelManager level, string folder, string reportName, List<string> feedbackFailures)
        {
            string id = level.Data.id;
            // La puerta no cierra si la balsa ocupa el umbral. Aquí interesa observar un ciclo completo.
            if (id != "W5-4")
                Assert.That(OnlineHazardProbe.Trigger(level.Raft.GetComponent<NetworkRaft>(), id), Is.True, id);
            string result = Path.Combine(folder, reportName + ".result");
            yield return Wait(() => File.Exists(result), 22f);
            Assert.That(File.Exists(result), Is.True, id);
            yield return new WaitForSecondsRealtime(0.25f);
            string report = ReadGuestFile(result);
            TestContext.WriteLine(reportName + " " + report);
            if (!report.Contains("visible=True;kinematic=True;simulates=False") || report.Contains("warnings=0;"))
                feedbackFailures.Add(reportName + " " + report);
            string expectedSound = null;
            switch (id)
            {
                case "W2-1": expectedSound = "BarrelExplode"; break;
                case "W4-5": expectedSound = "RockWarn"; break;
                case "W5-4": expectedSound = "GateOpen"; break;
                case "W6-4": expectedSound = "CoconutWhistle"; break;
            }
            if (expectedSound != null && !report.Contains(expectedSound))
                feedbackFailures.Add(id + " falta " + expectedSound);
        }

        private static IEnumerator Wait(Func<bool> condition, float seconds) =>
            OnlineStoryProbe.WaitUntil(condition, Time.realtimeSinceStartup + seconds);

        private static string ReadGuestFile(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file);
            return reader.ReadToEnd();
        }

        private static bool CanStart() =>
            GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true;
    }
}
#endif
