using System;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.UI;
using GasSafari.VFX;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed partial class OnlineStoryRound
    {
        private readonly NetworkManager manager;
        private readonly LevelManager level;
        private readonly LevelHud hud;
        private readonly CheckpointSystem checkpoints;
        private readonly RaftCameraRig cameraRig;
        private readonly ResultsController results;
        private readonly OnlineWorldState world;
        private readonly OnlineWorldFeedback feedback;
        private readonly GameObject prefab;
        private NetworkRaft raft;
        private NetworkCrew crew;
        private bool sendWorldSnapshot;
        private readonly OnlineMatch match;
        private readonly Action returnToRoom;
        private readonly Action leave;

        public int SceneIndex => level.gameObject.scene.buildIndex;
        public bool HasRaft => raft != null && raft.IsSpawned;
        public bool CanResume => HasRaft && level.State < LevelState.Finished;
        public event Action<LevelResults> ResultsReady;

        public OnlineStoryRound(NetworkManager manager, LevelManager level, GameObject prefab,
            Action returnToRoom, Action leave, OnlineMatch match = null)
        {
            this.manager = manager;
            this.match = match;
            this.level = level;
            this.prefab = prefab;
            var scene = level.gameObject.scene;
            level.PrepareOnline(!manager.IsServer);
            hud = UnityEngine.Object.FindFirstObjectByType<LevelHud>();
            cameraRig = UnityEngine.Object.FindFirstObjectByType<RaftCameraRig>();
            checkpoints = UnityEngine.Object.FindFirstObjectByType<CheckpointSystem>();
            results = UnityEngine.Object.FindFirstObjectByType<ResultsController>();
            feedback = new OnlineWorldFeedback(manager, scene);
            world = new OnlineWorldState(scene, manager.IsServer);
            if (results != null && manager.IsServer)
                results.ResultsReady += result => ResultsReady?.Invoke(result);
            foreach (var screen in UnityEngine.Object.FindObjectsByType<ResultsScreen>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                screen.ConfigureOnlineResults(manager.IsServer);
                screen.NextRequested += returnToRoom;
                screen.MapRequested += leave;
            }

            var pause = UnityEngine.Object.FindFirstObjectByType<PauseController>();
            if (pause != null)
            {
                pause.QuitToMapRequested += leave;
                pause.OptionsRequested += () => OptionsOverlay.Open(OptionsScreen.TAB_AUDIO);
                pause.ControlsRequested += () => OptionsOverlay.Open(OptionsScreen.TAB_CONTROLS);
            }
            this.returnToRoom = returnToRoom;
            this.leave = leave;
            if (match != null && match.IsTeamRace)
                CreateTeamMode(returnToRoom, leave);
        }

        public void Begin(byte[] lineup, OnlineRoster roster, PlayerSlot localPlayer)
        {
            if (teamMode != null)
            {
                BeginTeams(lineup, roster, localPlayer);
                return;
            }
            raft = level.Spawner.PrepareOnlineRaft(prefab);
            level.Spawner.SetOnlineRaft(raft);
            if (checkpoints != null)
            {
                checkpoints.BindRaft(raft.Raft);
                checkpoints.RaftRespawned += OnRaftRespawned;
            }
            raft.NetworkObject.Spawn(destroyWithScene: true);
            crew = raft.GetComponent<NetworkCrew>();
            crew.BindRumble(level.Spawner.Rumble, localPlayer);
            for (int seat = 0; seat < lineup.Length; seat++)
            {
                ulong owner = roster.OwnerAt(seat);
                if (owner == OnlineRoster.EmptyOwner)
                    owner = OnlineRoster.BotOwner;
                var source = owner == manager.LocalClientId ? localPlayer?.CommandSource : raft.Commands.GetRemoteSource(owner);
                crew.AssignMatchSeat(seat, owner, lineup[seat], source);
            }

            BindPresentation();
            level.BeginPrepared();
            BeginHostIntro();
        }

        private void OnRaftRespawned(Raft.RaftController target)
        {
            if (raft != null && target == raft.Raft)
                raft.SnapToRespawn();
            else if (orangeRaft != null && target == orangeRaft.Raft)
                orangeRaft.SnapToRespawn();
        }

        public void AttachReplica(NetworkCrew networkCrew, PlayerSlot localPlayer)
        {
            // Un invitado que vuelve a mitad de una Carrera por Equipos todavía no sabe el modo: guarda cada balsa.
            replicaPlayer = localPlayer;
            if (!replicaCrews.Contains(networkCrew))
                replicaCrews.Add(networkCrew);
            if (teamMode != null)
            {
                AttachTeamReplica(networkCrew, localPlayer);
                return;
            }
            crew = networkCrew;
            raft = crew.GetComponent<NetworkRaft>();
            crew.BindReplicaInput(localPlayer?.CommandSource);
            crew.BindRumble(level.Spawner.Rumble, localPlayer);
            BindPresentation();
            if (Services.Music != null)
                Services.Music.PlayLevel(level.Data.musicId, level.Data.isBoss);
        }

        private void BindPresentation()
        {
            level.Spawner.SetOnlineRaft(raft);
            level.Spawner.SetOnlineCrew(crew);
            level.BindCrocodiles();
            if (level.Defeat != null)
                level.Defeat.ReturnToMenu = leave;
            cameraRig?.Bind(raft.Raft);
            hud?.Bind(level);
            crew.CrewChanged += RefreshCrew;
        }

        private void RefreshCrew()
        {
            if (teamMode != null)
            {
                ShowTeamCrews();
                return;
            }
            level.Spawner.SetOnlineCrew(crew);
            hud?.RefreshOnlineCrew();
        }

        public bool TryChangeControl(int seat, ulong owner)
        {
            // Carrera por Equipos: el cupo está en una de las dos tripulaciones.
            if (!HasRaft || !(crew.ChangeMatchControl(seat, owner) ||
                orangeCrew != null && orangeCrew.ChangeMatchControl(seat, owner)))
                return false;
            sendWorldSnapshot |= owner != OnlineRoster.BotOwner;
            return true;
        }

        public void WriteState(ref FastBufferWriter writer)
        {
            writer.WriteValueSafe((byte)level.State);
            writer.WriteValueSafe(level.Timer.Total);
            writer.WriteValueSafe((sbyte)level.CountdownValue);
            writer.WriteValueSafe(level.State == LevelState.Intro ? introToken : 0);
            writer.WriteValueSafe(checkpoints != null ? checkpoints.CurrentIndex : 0);
            writer.WriteValueSafe(checkpoints != null ? checkpoints.Active.Count - 1 : 0);
            writer.WriteValueSafe(hud != null ? hud.Progress.Mangos : 0);
            if (teamMode != null)
                WriteTeam(ref writer);
            CrocodileEncounter.WriteSnapshot(level.Crocodiles, ref writer);
            StoryBossEncounter.WriteSnapshot(level.StoryBoss, ref writer);
            // PV-86: derrota decidida por el anfitrión.
            writer.WriteValueSafe(level.Defeat != null && level.Defeat.IsDefeated);
            world.WriteChanges(ref writer, sendWorldSnapshot);
            sendWorldSnapshot = false;
            feedback.Write(ref writer);
        }

        public void ApplyState(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte state);
            reader.ReadValueSafe(out float time);
            reader.ReadValueSafe(out sbyte countdown);
            reader.ReadValueSafe(out int narrativeToken);
            reader.ReadValueSafe(out int checkpoint);
            reader.ReadValueSafe(out int checkpointCount);
            reader.ReadValueSafe(out int mangos);
            if (teamMode != null)
                ReadTeam(ref reader);
            ApplyIntroState(narrativeToken, (LevelState)state);
            level.ApplyReplicaState((LevelState)state, time, countdown);
            if (HasRaft)
                hud?.Progress.ApplyReplicaProgress(checkpoint, checkpointCount, mangos);
            CrocodileEncounter.ReadSnapshot(level.Crocodiles, ref reader);
            StoryBossEncounter.ReadSnapshot(level.StoryBoss, ref reader);
            reader.ReadValueSafe(out bool defeated);
            level.Defeat?.ApplyReplica(defeated);
            world.ApplyChanges(ref reader);
            feedback.Apply(ref reader);
        }

        public void Dispose() => feedback.Dispose();

        public void ApplyResults(LevelResults result)
        {
            level.ApplyReplicaState(LevelState.Results, result.Time, -1);
            results?.ApplyOnlineResults(result);
        }
    }
}
