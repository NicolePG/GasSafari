#if UNITY_EDITOR_WIN
using System;
using System.Collections;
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
        public IEnumerator GuestReceivesFeedbackInEveryWorld()
        {
            string root = Path.GetFullPath("Builds/Online-2026-11-30");
            string exe = Path.Combine(root, "GasSafari.exe");
            Assert.That(File.Exists(exe), Is.True, exe);
            string folder = Path.Combine(root, "hazards-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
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
                var creating = OnlineStoryProbe.OpenTestRoom(session, relayOnly: false);
                yield return Wait(() => creating.IsCompleted, 30f);
                Assert.That(session.RoomCode, Is.Not.Null.And.Not.Empty, session.StatusKey);
                OnlineStoryProbe.Click("ChooseCharacter");
                guest = Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    Arguments = $"-gasSafariProfile online-hazards {OnlineStoryProbe.HazardArgument} " +
                        $"{OnlineStoryProbe.GuestArgument} {session.RoomCode} \"{folder}\" " +
                        $"-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "guest.log")}\""
                });
                yield return Wait(CanStart, 55f);
                Assert.That(CanStart(), Is.True, session.StatusKey);
                foreach (string id in OnlineHazardProbe.Levels)
                {
                    Assert.That(OnlineHazardProbe.Select(session, id), Is.True, id);
                    OnlineStoryProbe.Click("Start");
                    string ready = Path.Combine(folder, id + ".ready");
                    yield return Wait(() => File.Exists(ready), 45f);
                    Assert.That(File.Exists(ready), Is.True, id + ": el invitado no llegó al nivel");
                    var level = LevelManager.Current;
                    Assert.That(level?.Data.id, Is.EqualTo(id));
                    Assert.That(OnlineHazardProbe.Trigger(level.Raft.GetComponent<NetworkRaft>(), id), Is.True, id);
                    string result = Path.Combine(folder, id + ".result");
                    yield return Wait(() => File.Exists(result), 17f);
                    Assert.That(File.Exists(result), Is.True, id);
                    string report = File.ReadAllText(result);
                    TestContext.WriteLine(id + " " + report);
                    StringAssert.Contains("visible=True;kinematic=True;simulates=False", report, id);
                    StringAssert.DoesNotContain("warnings=0;", report, id);
                    switch (id)
                    {
                        case "W2-1": StringAssert.Contains("BarrelExplode", report, id); break;
                        case "W4-5": StringAssert.Contains("RockWarn", report, id); break;
                        case "W5-4": StringAssert.Contains("GateOpen", report, id); break;
                        case "W6-4": StringAssert.Contains("CoconutWhistle", report, id); break;
                    }
                    level.EndRun();
                    yield return Wait(() => GameObject.Find("Next")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true, 20f);
                    OnlineStoryProbe.Click("Next");
                    yield return Wait(CanStart, 25f);
                    Assert.That(CanStart(), Is.True, id + ": regreso a la sala");
                }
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

        private static IEnumerator Wait(Func<bool> condition, float seconds) =>
            OnlineStoryProbe.WaitUntil(condition, Time.realtimeSinceStartup + seconds);

        private static bool CanStart() =>
            GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true;
    }
}
#endif
