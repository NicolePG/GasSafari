using System;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Level;
using GasSafari.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GasSafari.Online
{
    internal sealed partial class OnlineMatch
    {
        private NetworkSceneManager networkScenes;
        private OnlineStoryRound round;
        private PlayerSlot localSlot;
        private byte[] lineup;
        private string loadingScene;
        private bool returning;
        private readonly Action leave;
        private bool CanResumeRound => !returning && loadingScene == null && round?.CanResume == true;

        public bool IsPlaying { get; private set; }
        public event Action LoadFailed;

        private void AttachScenes()
        {
            networkScenes = manager.SceneManager;
            networkScenes.OnSceneEvent += OnSceneEvent;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachRoundMessages();
        }

        private void DetachScenes()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (networkScenes != null)
                networkScenes.OnSceneEvent -= OnSceneEvent;
            networkScenes = null;
            DetachRoundMessages();
            ClearRound();
            loadingScene = null;
            returning = false;
            IsPlaying = false;
            SceneLoader.HideNetworkLoading();
        }

        public void StartLevel()
        {
            if (!CanStart || catalog.NetworkRaftPrefab == null)
                return;
            var data = IsTeamRace ? BeginTeamSeries() : levels[levelIndex];
            if (data == null)
                return;
            lineup = Roster.Lineup(catalog.characters.Length);
            IsInRoom = false;
            PublishRoom();
            if (networkScenes.LoadScene(data.sceneName, LoadSceneMode.Single) == SceneEventProgressStatus.Started)
                return;
            IsInRoom = true;
            PublishRoom();
            LoadFailed?.Invoke();
        }

        private void ReturnToRoom()
        {
            if (!IsHost || !IsPlaying || loadingScene != null)
                return;
            if (networkScenes.LoadScene(SceneLoader.MENU_SCENE, LoadSceneMode.Single) != SceneEventProgressStatus.Started)
                LoadFailed?.Invoke();
        }

        private void OnSceneEvent(SceneEvent sceneEvent)
        {
            string name = sceneEvent.SceneName;
            switch (sceneEvent.SceneEventType)
            {
                case SceneEventType.Load:
                    if (name == SceneLoader.MENU_SCENE && IsPlaying)
                        PrepareReturn(name);
                    else
                    {
                        var data = catalog.FindLevelByScene(name);
                        if (data != null)
                            PrepareLevel(data);
                    }
                    break;

                case SceneEventType.LoadEventCompleted:
                    if (!IsHost || name != loadingScene)
                        return;
                    // A client whose load timed out can't participate in this round.
                    foreach (ulong id in sceneEvent.ClientsThatTimedOut)
                    {
                        if (id == NetworkManager.ServerClientId)
                        {
                            leave();
                            return;
                        }
                        manager.DisconnectClient(id);
                        OnDisconnected(id);
                    }

                    loadingScene = null;
                    if (returning)
                    {
                        returning = false;
                        IsInRoom = true;
                        IsPlaying = false;
                        Roster.ReleaseReservations();
                        PublishRoom();
                        SceneLoader.HideNetworkLoading();
                    }
                    else if (round != null)
                    {
                        round.Begin(lineup, Roster, localSlot);
                        SceneLoader.HideNetworkLoading();
                    }
                    else
                    {
                        leave();
                    }
                    break;
            }
        }

        private void PrepareLevel(LevelData data)
        {
            // Carrera por Equipos pasa de una pista a la otra sin volver a la sala.
            if (round != null)
                ClearRound();
            loadingScene = data.sceneName;
            returning = false;
            IsInRoom = false;
            IsPlaying = true;
            var session = Services.Session;
            session.IsOnline = true;
            session.ModeId = session.RunMode = IsTeamRace ? ProgressionRulesTeamRace : ProgressionRulesStory;
            session.CurrentLevel = data;
            session.Modifiers.Clear();
            Services.InputHub.DisableJoining();
            localSlot = Services.InputHub.JoinOnlinePlayer();
            LevelFlow.InGameFlow = false;
            LevelFlow.AssistArmed = false;
            SceneLoader.ShowNetworkLoading(data);
            Changed?.Invoke();
        }

        private void PrepareReturn(string name)
        {
            returning = true;
            loadingScene = name;
            ClearRound();
            MenuRequest.StartAt = MenuRequest.Start.OnlineRoom;
            SceneLoader.ShowNetworkLoading(null);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var level = LevelManager.Current;
            // NGO's initial synchronization can load the current level without a Load event.
            if (!IsPlaying && manager.IsClient && !manager.IsConnectedClient && level != null &&
                level.gameObject.scene == scene && catalog.FindLevelByScene(scene.name) is LevelData data)
                PrepareLevel(data);
            if (!IsPlaying || returning || scene.name != loadingScene || level == null || level.gameObject.scene != scene)
                return;
            round = new OnlineStoryRound(manager, level, catalog.NetworkRaftPrefab, ReturnToRoom, leave, this);
            round.ResultsReady += SendResults;
        }

        internal void AttachReplica(NetworkCrew crew)
        {
            if (!IsPlaying || returning || round == null || manager.IsServer)
                return;
            round.AttachReplica(crew, localSlot);
        }

        private void ClearRound()
        {
            if (round != null)
            {
                round.ResultsReady -= SendResults;
                round.Dispose();
            }
            round = null;
            if (Services.IsReady)
                Services.Session.IsOnline = false;
        }

        public void ExitToMenu()
        {
            MenuRequest.StartAt = MenuRequest.Start.MainMenu;
            SceneLoader.LoadMenu(MenuRequest.Start.MainMenu);
        }

        private const string ProgressionRulesStory = GasSafari.Progression.ProgressionRules.MODE_STORY;
        private const string ProgressionRulesTeamRace = GasSafari.Progression.ProgressionRules.MODE_TEAM_RACE;
    }
}
