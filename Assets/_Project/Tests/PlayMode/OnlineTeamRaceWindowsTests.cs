#if UNITY_EDITOR_WIN
using System.Collections;
using System.Diagnostics;
using System.IO;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Modes;
using GasSafari.Online;
using GasSafari.Save;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // M8-06: Carrera por Equipos online entre el editor (anfitrión, Azul) y el Development Build (invitado, Naranja) por
    // Lobby y Relay. W1-3 completa de la salida a la meta, resultados de la serie iguales en las dos instancias y carga
    // de la carrera 2 sin volver a la sala.
    public sealed class OnlineTeamRaceWindowsTests
    {
        internal const string DevelopmentBuildDirectory = "Builds/PV-72-Team";
        private const float Budget = 600f;

        [UnityTest, Explicit("Requires the current Windows development build and a UGS project."), Timeout(660000)]
        public IEnumerator EditorAndBuildRaceW1_3InTeams()
        {
            var root = Path.GetFullPath(DevelopmentBuildDirectory);
            var exe = Path.Combine(root, "GasSafari.exe");
            Assert.IsTrue(File.Exists(exe), exe);
            var folder = Path.Combine(root, "team-" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            float deadline = Time.realtimeSinceStartup + Budget;
            Process guest = null;
            NetSession session = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("01_Titulo");
                yield return OnlineStoryProbe.WaitUntil(() => Services.IsReady && MenuApp.Current?.Top != null, deadline);
                Services.Progression.Initialize(new SaveSystem(Path.Combine(folder, "host-save.json")));
                OnlineStoryProbe.ShowRoom();
                session = NetSession.GetOrCreate();
                yield return OnlineStoryProbe.WaitUntil(() => !session.IsBusy, Mathf.Min(deadline, Time.realtimeSinceStartup + 15f));
                if (session.RoomCode != null)
                {
                    var leavePrevious = session.LeaveAsync();
                    yield return OnlineStoryProbe.WaitUntil(() => leavePrevious.IsCompleted, deadline);
                }
                var create = session.CreateAsync();
                yield return OnlineStoryProbe.WaitUntil(() => create.IsCompleted, deadline);
                Assert.That(session.RoomCode, Is.Not.Null.And.Not.Empty, session.StatusKey);
                Assert.IsTrue(OnlineTeamRaceProbe.PrepareHostRoom(session, "W1-3"), "No se pudo elegir Equipos con W1-3.");
                OnlineStoryProbe.Click("ChooseCharacter");

                string outcome = Path.Combine(folder, OnlineTeamRaceProbe.OutcomeFile);
                string guestStage = Path.Combine(folder, "guest.stage");
                string guestFinal = Path.Combine(folder, "guest.outcome");
                guest = Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    Arguments = $"{OnlineTeamRaceProbe.Argument} -gasSafariProfile m806-trial {OnlineStoryProbe.GuestArgument} {session.RoomCode} \"{folder}\" " +
                        $"-screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile \"{Path.Combine(folder, "guest.log")}\""
                });
                bool GuestIsReady() => Read(guestStage).StartsWith("character") &&
                    GameObject.Find("Start")?.GetComponent<UnityEngine.UI.Button>()?.interactable == true && session.PlayerCount == 2;
                yield return OnlineStoryProbe.WaitUntil(() => GuestIsReady() || File.Exists(guestFinal) || guest.HasExited,
                    Mathf.Min(deadline, Time.realtimeSinceStartup + 90f));
                Assert.IsTrue(GuestIsReady(), File.Exists(guestFinal) ? Read(guestFinal) :
                    guest.HasExited ? $"El invitado salió con código {guest.ExitCode}." : "La sala sigue esperando al invitado.");
                Assert.AreEqual(TeamRaceMode.ORANGE, TeamRaceSeries.TeamOf(1), "El invitado entra al equipo con menos jugadores.");

                OnlineStoryProbe.Click("Start");
                yield return OnlineStoryProbe.WaitUntil(() => OnlineTeamRaceProbe.RaceRunning(0), Mathf.Min(deadline, Time.realtimeSinceStartup + 60f));
                Assert.IsTrue(OnlineTeamRaceProbe.RaceRunning(0), "La carrera 1 no arrancó: " + session.StatusKey);
                string hostView = OnlineTeamRaceProbe.Describe();
                File.WriteAllText(Path.Combine(folder, "host-race0.txt"), hostView);
                StringAssert.Contains("team=0;view=0;camera=0;crews=2;avatars=4;own=True;track=W1-3", hostView);

                var cues = OnlineTeamRaceProbe.CountCues(1);
                yield return OnlineStoryProbe.WaitUntil(() => cues() > 0, Mathf.Min(deadline, Time.realtimeSinceStartup + 20f));
                Assert.Greater(cues(), 0, "El pedo del invitado no llegó a su balsa Naranja.");
                var guestRace0 = Read(Path.Combine(folder, OnlineTeamRaceProbe.StageFile));
                StringAssert.Contains("team=1;view=1;camera=1;crews=2;avatars=4;own=True;track=W1-3", guestRace0);

                OnlineTeamRaceProbe.Autopilot();
                yield return OnlineStoryProbe.WaitUntil(() => OnlineTeamRaceProbe.ResultsShown, deadline);
                Assert.IsTrue(OnlineTeamRaceProbe.ResultsShown, "W1-3 no llegó a la meta con resultados de la serie.");
                string signature = OnlineTeamRaceProbe.ResultSignature;
                File.WriteAllText(Path.Combine(folder, "host-results.txt"), signature);
                string stageFile = Path.Combine(folder, OnlineTeamRaceProbe.StageFile);
                yield return OnlineStoryProbe.WaitUntil(() => Read(stageFile).Contains("results "),
                    Mathf.Min(deadline, Time.realtimeSinceStartup + 15f));
                StringAssert.Contains("results " + signature + ";next=wait", Read(stageFile));

                OnlineTeamRaceProbe.PressNext();
                yield return OnlineStoryProbe.WaitUntil(() => OnlineTeamRaceProbe.RaceRunning(1), Mathf.Min(deadline, Time.realtimeSinceStartup + 60f));
                Assert.IsTrue(OnlineTeamRaceProbe.RaceRunning(1), "La carrera 2 no arrancó.");
                yield return OnlineStoryProbe.WaitUntil(() => File.Exists(outcome), Mathf.Min(deadline, Time.realtimeSinceStartup + 30f));
                Assert.IsTrue(File.Exists(outcome), "Sin resumen del invitado.");
                string guestOutcome = Read(outcome);
                StringAssert.StartsWith("ok;" + signature, guestOutcome);
                StringAssert.EndsWith("errors=0", guestOutcome);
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

        // El invitado escribe estos archivos mientras corre: leer sin bloquear su escritura.
        private static string Read(string path)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (IOException)
            {
                return string.Empty;
            }
        }
    }
}
#endif
