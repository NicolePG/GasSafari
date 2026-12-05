#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;

namespace GasSafari.Online
{
    public static class OnlineReconnectProbe
    {
        public const string RelaunchArgument = "-gasSafariReconnectRelaunch";

        public static void DriveHost(PlayerAvatar avatar) => RaftSpawner.AttachBot(avatar,
            new PlayerSlot(0, avatar.PlayerColor, null, null) { IsBot = true, Character = avatar.Character });

        public static void SetDelay(NetSession session, int delayMs) => session.SetTrialDelay(delayMs);

        // La tripulación donde está el cupo de esta instancia (en Carrera por Equipos puede ser la balsa Naranja).
        private static NetworkCrew LocalCrew()
        {
            foreach (var crew in UnityEngine.Object.FindObjectsByType<NetworkCrew>(FindObjectsSortMode.None))
                if (crew.IsSpawned && crew.LocalSeat >= 0 && crew.GetAvatar(crew.LocalSeat) != null)
                    return crew;
            return null;
        }

        internal static IEnumerator WatchGuest(NetSession session, string code, string folder, float deadline, bool relaunched = false)
        {
            bool resumed = relaunched;
            bool teamViewRecorded = false;
            float nextMemorySample = 0f;
            string memoryPath = Path.Combine(folder, "guest-unity-memory.csv");
            LevelManager previous = null;
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            void RecordError(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    File.AppendAllText(Path.Combine(folder, "guest.errors"), message + "\n");
            }
            Application.logMessageReceived += RecordError;
            try
            {
                while (Time.realtimeSinceStartup < deadline)
                {
                    if (!resumed && File.Exists(Path.Combine(folder, "reconnect.request")))
                    {
                        var leaving = session.LeaveAsync();
                        yield return OnlineStoryProbe.WaitUntil(() => leaving.IsCompleted, deadline);
                        yield return OnlineStoryProbe.WaitUntil(() => MenuApp.Current?.Top is MainMenuScreen, deadline);
                        File.WriteAllText(Path.Combine(folder, "reconnect.offline"), "offline");
                        yield return OnlineStoryProbe.WaitUntil(() => File.Exists(Path.Combine(folder, "reconnect.allow")), deadline);
                        var joining = session.JoinAsync(code);
                        yield return OnlineStoryProbe.WaitUntil(() => joining.IsCompleted, deadline);
                        File.WriteAllText(Path.Combine(folder, "reconnect.join"), session.StatusKey ?? string.Empty);
                        resumed = true;
                    }

                    var level = LevelManager.Current;
                    if (level != null && level.Raft != null && Time.realtimeSinceStartup >= nextMemorySample)
                    {
                        nextMemorySample = Time.realtimeSinceStartup + 10f;
                        double reservedMiB = Profiler.GetTotalReservedMemoryLong() / 1048576d;
                        File.AppendAllText(memoryPath, FormattableString.Invariant($"{level.Data.id},{reservedMiB:F1}\n"));
                    }
                    var crew = level != null && level.Raft != null ? LocalCrew() : null;
                    if (relaunched && !teamViewRecorded && crew != null && OnlineTeamRaceProbe.RaceRunning(0))
                    {
                        File.WriteAllText(Path.Combine(folder, "reconnect.team"), OnlineTeamRaceProbe.Describe());
                        teamViewRecorded = true;
                    }
                    if (level != null && level != previous && level.State == LevelState.Running && crew != null)
                    {
                        previous = level;
                        var avatar = crew.GetAvatar(crew.LocalSeat);
                        string phase = resumed ? "resumed" : "initial";
                        File.WriteAllText(Path.Combine(folder, $"{level.Data.id}.{phase}"),
                            $"{crew.LocalSeat}|{avatar.Character.name}|{crew.GetComponent<Raft.RaftController>().Body.isKinematic}");
                        for (int press = 0; press < 3; press++)
                        {
                            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                            yield return null;
                            yield return null;
                            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                            yield return new WaitForSecondsRealtime(0.8f);
                        }
                    }

                    var menu = MenuApp.Current;
                    if (resumed && session.RoomCode == null && menu?.Top is MainMenuScreen && menu.IsToastVisible)
                    {
                        bool localized = menu.ToastText == LocalizedText.Table.Get(NetSession.HostConnectionLostKey);
                        File.WriteAllText(Path.Combine(folder, "reconnect.host-loss"), localized.ToString());
                        Application.Quit(localized ? 0 : 1);
                        yield break;
                    }
                    yield return null;
                }
            }
            finally
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Application.logMessageReceived -= RecordError;
            }
        }
    }
}
#endif
