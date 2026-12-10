#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Save;
using GasSafari.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GasSafari.Online
{
    // Opt-in Windows guest for the two-process acceptance test.
    public sealed class OnlineStoryProbe : MonoBehaviour
    {
        public const string GuestArgument = "-gasSafariOnlineTrial";
        public const float Timeout = 480f;
        public const string RelayOnlyArgument = "-gasSafariRelayOnly";
        public const string HazardArgument = "-gasSafariHazardTrial";
        public const string DamGateArgument = "-gasSafariDamGateTrial";
        public const string ReconnectArgument = "-gasSafariReconnectTrial";
        public const string VisualArgument = "-gasSafariVisualTrial";
        public const string RaftMeasurementArgument = "-gasSafariRaftMeasurement";
        public const string CheckpointCrocodilesArgument = "-gasSafariCheckpointCrocodiles";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isEditor)
                return;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, GuestArgument);
            if (index >= 0 && index + 2 < args.Length)
            {
                var runner = new GameObject(nameof(OnlineStoryProbe)).AddComponent<OnlineStoryProbe>();
                DontDestroyOnLoad(runner);
                bool relayOnly = Array.IndexOf(args, RelayOnlyArgument) >= 0;
                bool hazards = Array.IndexOf(args, HazardArgument) >= 0;
                bool gatesOnly = Array.IndexOf(args, DamGateArgument) >= 0;
                bool reconnect = Array.IndexOf(args, ReconnectArgument) >= 0;
                runner.StartCoroutine(runner.RunGuest(args[index + 1], args[index + 2], relayOnly, hazards, gatesOnly, reconnect));
            }
        }

        public static void Autopilot(ExecutionLevel level)
        {
            foreach (var avatar in level.Manager.Avatars)
                RaftSpawner.AttachBot(avatar, new PlayerSlot(0, avatar.PlayerColor, null, null)
                    { IsBot = true, Character = avatar.Character });
        }

        private static Button FindButton(string name) => GameObject.Find(name)?.GetComponent<Button>();

        public static void Click(string name)
        {
            var button = FindButton(name);
            if (button != null && button.interactable)
                button.onClick.Invoke();
        }

        public static void ShowRoom()
        {
            MenuApp.Current.GoTo<MainMenuScreen>();
            MenuApp.Current.Push<OnlineRoomScreen>();
        }

        public static System.Threading.Tasks.Task OpenTestRoom(NetSession session, bool relayOnly) =>
            relayOnly ? session.OpenRelayTrialAsync() : session.CreateAsync();

        private IEnumerator RunGuest(string code, string folder, bool relayOnly, bool hazards, bool gatesOnly, bool reconnect)
        {
            string outcome = Path.Combine(folder, "guest.outcome");
            string stage = Path.Combine(folder, "guest.stage");
            float deadline = Time.realtimeSinceStartup + (reconnect ? 880f : Timeout);
            yield return WaitUntil(() => Services.IsReady && MenuApp.Current?.Top != null, deadline);
            Services.Progression.Initialize(new SaveSystem(Path.Combine(folder, "guest-save.json")));
            ShowRoom();
            var session = NetSession.GetOrCreate();
            if (relayOnly)
                _ = session.OpenRelayTrialAsync(code);
            else
                _ = session.JoinAsync(code);
            yield return WaitUntil(() => !session.IsBusy, deadline);
            if (session.RoomCode != code)
            {
                Finish(outcome, "join " + session.StatusKey);
                yield break;
            }
            File.WriteAllText(stage, "connected");
            if (reconnect && Array.IndexOf(Environment.GetCommandLineArgs(), OnlineReconnectProbe.RelaunchArgument) >= 0)
            {
                yield return OnlineReconnectProbe.WatchGuest(session, code, folder, deadline, relaunched: true);
                yield break;
            }
            float selectionDeadline = Mathf.Min(deadline, Time.realtimeSinceStartup + 20f);
            yield return WaitUntil(() => FindButton("ChooseCharacter")?.interactable == true, selectionDeadline);
            if (FindButton("ChooseCharacter")?.interactable != true)
            {
                Finish(outcome, "selection unavailable: seat " + session.Match.LocalSeat);
                yield break;
            }
            int abilityRound = OnlineAbilityProbe.RoundFromArgs();
            if (abilityRound > 0)
            {
                session.Match.SelectCharacter(OnlineAbilityProbe.CharacterIndex(OnlineAbilityProbe.GuestCharacter(abilityRound)));
                File.WriteAllText(stage, "character requested: " + OnlineAbilityProbe.GuestCharacter(abilityRound));
                yield return OnlineAbilityProbe.WatchGuest(session, folder, deadline, abilityRound);
                yield break;
            }
            Click("ChooseCharacter");
            File.WriteAllText(stage, "character confirmed: seat " + session.Match.LocalSeat);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), VisualArgument) >= 0)
            {
                yield return OnlineVisualProbe.WatchGuest(session, folder, deadline);
                yield break;
            }
            if (hazards || gatesOnly)
            {
                yield return OnlineHazardProbe.WatchGuest(session, folder, deadline, gatesOnly);
                yield break;
            }
            if (OnlineTeamRaceProbe.Requested)
            {
                yield return OnlineTeamRaceProbe.WatchGuest(session, folder, deadline);
                yield break;
            }
            if (reconnect)
            {
                yield return OnlineReconnectProbe.WatchGuest(session, code, folder, deadline);
                yield break;
            }
            if (OnlineStoryBossProbe.DefeatRequested)
            {
                yield return OnlineStoryBossProbe.WatchDefeat(session, folder, outcome, deadline);
                yield break;
            }
            if (OnlineStoryBossProbe.Requested)
            {
                yield return OnlineStoryBossProbe.WatchGuest(session, folder, outcome, deadline);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), CheckpointCrocodilesArgument) >= 0)
            {
                yield return WatchCheckpointCrocodiles(session, folder, outcome, deadline);
                yield break;
            }
            yield return WaitUntil(() => LevelManager.Current != null && LevelManager.Current.State == LevelState.Running, deadline);
            var level = LevelManager.Current;
            if (level == null || level.Data.id != "W1-1" || level.State != LevelState.Running)
            {
                Finish(outcome, "load " + session.StatusKey);
                yield break;
            }
            var trial = new ExecutionLevel(level, folder, "guest");
            bool measureRaft = Array.IndexOf(Environment.GetCommandLineArgs(), RaftMeasurementArgument) >= 0;
            yield return trial.ObserveWithGuestInput(deadline, measureRaft);
            if (trial.Results == null)
            {
                Finish(outcome, "finish timed out");
                yield break;
            }
            string signature = trial.ResultSignature;
            bool saved = Services.Progression.Data.FindLevel("W1-1") != null;
            yield return WaitUntil(() => MenuApp.Current != null && MenuApp.Current.Top is OnlineRoomScreen, deadline);
            bool returned = MenuApp.Current != null && MenuApp.Current.Top is OnlineRoomScreen && session.RoomCode == code;
            File.WriteAllText(outcome, "results=" + signature + ";saved=" + saved + ";returned=" + returned);
            yield return session.LeaveAsync();
            Application.Quit(saved || !returned ? 1 : 0);
        }

        private static IEnumerator WatchCheckpointCrocodiles(NetSession session, string folder, string outcome, float deadline)
        {
            yield return WaitUntil(() => FindFirstObjectByType<StoryPlayer>() != null, deadline);
            var intro = FindFirstObjectByType<StoryPlayer>();
            if (intro == null || LevelManager.Current.State != LevelState.Intro)
            {
                Finish(outcome, "guest did not play the vignette before the countdown");
                yield break;
            }
            File.WriteAllText(Path.Combine(folder, "guest.intro"), "shown");
            yield return WaitUntil(() => LevelManager.Current.Crocodiles?.VisibleCount > 0, deadline);
            var pack = LevelManager.Current.Crocodiles;
            var count = pack != null ? pack.VisibleCount : 0;
            File.WriteAllText(outcome, "crocodiles=" + count);
            yield return session.LeaveAsync();
            Application.Quit(count == 2 ? 0 : 1);
        }

        private static void Finish(string path, string error)
        {
            File.WriteAllText(path, error);
            Application.Quit(1);
        }

        public static IEnumerator WaitUntil(Func<bool> condition, float deadline)
        {
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
        }
    }
}
#endif
