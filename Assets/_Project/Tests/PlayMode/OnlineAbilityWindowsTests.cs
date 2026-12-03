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
    // M8-03: Rugido (fauna y obstáculo), Cuello Gancho, Panzazo y Fiesta Real durante una carrera online, con el editor como anfitrión y el
    // Development Build de Windows como invitado (Lobby y Relay). Reportes y registro del invitado en Screenshots/M8-03.
    public sealed class OnlineAbilityWindowsTests
    {
        internal const string BuildDirectory = "Builds/PV-66";

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(300000)]
        public IEnumerator AlexRoarsAndMelmanRescuesInW3_4() => Run(1);

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(300000)]
        public IEnumerator GloriaEscapesAndJulienChargesInW2_4() => Run(2);

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(300000)]
        public IEnumerator AlexRoarBreaksACrateInW2_1() => Run(3);

        private static IEnumerator Run(int round)
        {
            string exe = Path.GetFullPath(Path.Combine(BuildDirectory, "GasSafari.exe"));
            Assert.That(File.Exists(exe), Is.True, exe);
            string folder = Path.GetFullPath(Path.Combine("Screenshots", "M8-03",
                "ronda" + round + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")));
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
                OnlineAbilityProbe.SelectHost(session, round);
                yield return new WaitForSecondsRealtime(0.5f);
                guest = Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    Arguments = $"-gasSafariProfile online-abilities {OnlineAbilityProbe.Argument} {round} " +
                        $"{OnlineStoryProbe.GuestArgument} {session.RoomCode} \"{folder}\" " +
                        $"-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "guest.log")}\""
                });
                string guestName = OnlineAbilityProbe.GuestCharacter(round);
                bool GuestIsReady() => CanStart() &&
                    GameObject.Find("Player1")?.GetComponent<LocalizedText>()?.Label?.text.Contains(guestName) == true;
                yield return Wait(() => GuestIsReady() || guest.HasExited, 55f);
                Assert.That(GuestIsReady(), Is.True, ReadIfExists(Path.Combine(folder, "guest.stage")) ?? session.StatusKey);

                string id = OnlineAbilityProbe.Level(round);
                Assert.That(OnlineHazardProbe.Select(session, id), Is.True, id);
                OnlineStoryProbe.Click("Start");
                string ready = Path.Combine(folder, id + ".ready");
                yield return Wait(() => File.Exists(ready), 45f);
                Assert.That(File.Exists(ready), Is.True, id + ": el invitado no llegó al nivel");
                var level = LevelManager.Current;
                Assert.That(level?.Data.id, Is.EqualTo(id));
                yield return OnlineAbilityProbe.Observe(level, folder, true, round, Time.realtimeSinceStartup + 150f);

                var failures = new List<string>();
                foreach (string step in OnlineAbilityProbe.Steps(round))
                    foreach (string role in new[] { "host", "guest" })
                    {
                        string path = Path.Combine(folder, step + "-" + role + ".result");
                        string report = ReadIfExists(path) ?? "missing";
                        TestContext.WriteLine(step + " " + role + " " + report);
                        UnityEngine.Debug.Log("M8-03 " + role + " " + report);
                        if (!report.Contains("ok=True") || !report.EndsWith("errors=0"))
                            failures.Add(step + " " + role + ": " + report);
                    }
                if (level.State < LevelState.Finished)
                    level.EndRun();
                Assert.That(failures, Is.Empty, string.Join("\n", failures));
            }
            finally
            {
                if (session != null)
                    _ = session.LeaveAsync();
                if (guest != null)
                {
                    if (!guest.HasExited && !guest.WaitForExit(8000))
                        guest.Kill();
                    guest.Dispose();
                }
            }
        }

        private static IEnumerator Wait(Func<bool> condition, float seconds) =>
            OnlineStoryProbe.WaitUntil(condition, Time.realtimeSinceStartup + seconds);

        private static string ReadIfExists(string path) => File.Exists(path) ? OnlineAbilityProbe.ReadShared(path) : null;

        private static bool CanStart() =>
            GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true;
    }
}
#endif
