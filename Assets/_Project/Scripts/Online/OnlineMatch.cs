using System;
using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GasSafari.Online
{
    internal sealed partial class OnlineMatch
    {
        private const string RoomMessage = "gas.room.state";
        private const string ChoiceMessage = "gas.room.choice";
        private const string RefreshMessage = "gas.room.refresh";
        internal const string RoundInProgressKey = "online.error.round_in_progress";
        private readonly NetworkManager manager;
        private readonly GameCatalog catalog;
        private readonly List<LevelData> levels = new List<LevelData>();
        private bool started;
        private int levelIndex;

        public OnlineRoster Roster { get; } = new OnlineRoster();
        public event Action Changed;
        public bool IsHost => manager.IsHost;
        public bool IsInRoom { get; private set; } = true;
        public int LevelIndex => levelIndex;
        public ulong Ping => !IsHost && manager.IsConnectedClient
            ? manager.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId) : 0;
        public IReadOnlyList<LevelData> Levels => levels;
        public int LocalSeat => Roster.SeatOf(manager.LocalClientId);
        public bool CanStart => IsHost && IsInRoom && levelIndex < levels.Count &&
            Roster.CanStart(catalog.characters.Length) && CanStartTeams;

        public OnlineMatch(NetworkManager manager, GameCatalog catalog, Action leave)
        {
            this.manager = manager;
            this.catalog = catalog;
            this.leave = leave;
            if (catalog == null)
                return;
            foreach (var world in catalog.worlds)
                foreach (var level in world.levels)
                    if (level != null && Application.CanStreamedLevelBeLoaded(level.sceneName))
                        levels.Add(level);
        }

        public void Attach()
        {
            started = true;
            var messaging = manager.CustomMessagingManager;
            messaging.RegisterNamedMessageHandler(RoomMessage, ReceiveRoom);
            messaging.RegisterNamedMessageHandler(ChoiceMessage, ReceiveChoice);
            messaging.RegisterNamedMessageHandler(RefreshMessage, ReceiveRefresh);
            AttachTeamMessages();
            AttachScenes();
            if (!IsHost)
                return;
            foreach (ulong id in manager.ConnectedClientsIds)
                Roster.Add(id);
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
        }

        public void Detach()
        {
            if (!started)
                return;
            started = false;
            DetachScenes();
            manager.OnClientConnectedCallback -= OnConnected;
            manager.OnClientDisconnectCallback -= OnDisconnected;
            var messaging = manager.CustomMessagingManager;
            messaging?.UnregisterNamedMessageHandler(RoomMessage);
            messaging?.UnregisterNamedMessageHandler(ChoiceMessage);
            messaging?.UnregisterNamedMessageHandler(RefreshMessage);
            DetachTeamMessages();
            Roster.Clear();
            IsInRoom = true;
            levelIndex = 0;
        }

        public void RequestRoom()
        {
            if (IsHost)
            {
                PublishRoom();
                return;
            }
            using var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            writer.WriteValueSafe((byte)0);
            manager.CustomMessagingManager.SendNamedMessage(RefreshMessage, NetworkManager.ServerClientId, writer);
        }

        public void SelectLevel(int index)
        {
            if (!IsHost || !IsInRoom || index < 0 || index >= levels.Count)
                return;
            levelIndex = index;
            PublishRoom();
        }

        public void SelectCharacter(byte character)
        {
            if (!IsInRoom || LocalSeat < 0)
                return;
            if (IsHost)
            {
                ApplyChoice(manager.LocalClientId, character);
                return;
            }
            using var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            writer.WriteValueSafe(character);
            manager.CustomMessagingManager.SendNamedMessage(ChoiceMessage, NetworkManager.ServerClientId, writer);
        }

        private void ReceiveChoice(ulong sender, FastBufferReader reader)
        {
            if (!IsHost || !IsInRoom || !reader.TryBeginRead(sizeof(byte)))
                return;
            reader.ReadValue(out byte choice);
            ApplyChoice(sender, choice);
        }

        private void ApplyChoice(ulong sender, byte choice)
        {
            Roster.Select(sender, choice, catalog.characters.Length);
            PublishRoom();
        }

        private void OnConnected(ulong id)
        {
            if (id == NetworkManager.ServerClientId)
                return;
            if (!IsInRoom && !CanResumeRound)
            {
                manager.DisconnectClient(id);
                return;
            }

            int seat = Roster.ConfirmConnection(id);
            if (seat < 0)
            {
                manager.DisconnectClient(id);
                return;
            }
            if (IsInRoom)
            {
                PlaceNewSeat(seat);
                PublishRoom();
                return;
            }
            if (round.TryChangeControl(seat, id))
                PublishRoom();
            else
                manager.DisconnectClient(id);
        }

        private void OnDisconnected(ulong id)
        {
            if (id == NetworkManager.ServerClientId || manager.ShutdownInProgress)
                return;
            int seat = Roster.Disconnect(id, !IsInRoom && !returning);
            if (seat >= 0)
                round?.TryChangeControl(seat, OnlineRoster.BotOwner);
            if (IsInRoom)
                PublishRoom();
        }

        public bool Approve(ulong id, byte[] payload) => id == NetworkManager.ServerClientId ||
            (payload?.Length == 16 && Roster.ApproveConnection(id, new Guid(payload), IsInRoom, CanResumeRound));

        private void ReceiveRefresh(ulong sender, FastBufferReader reader)
        {
            if (IsHost && IsInRoom && manager.ConnectedClients.ContainsKey(sender))
                PublishRoom();
        }

        private void PublishRoom()
        {
            using var writer = new FastBufferWriter(128, Allocator.Temp);
            writer.WriteValueSafe(levelIndex);
            writer.WriteValueSafe(IsInRoom);
            for (int i = 0; i < GameSession.MAX_PLAYERS; i++)
            {
                writer.WriteValueSafe(Roster.OwnerAt(i));
                writer.WriteValueSafe(Roster.CharacterAt(i));
            }
            WriteTeamRoom(writer);
            foreach (ulong id in manager.ConnectedClientsIds)
                if (id != NetworkManager.ServerClientId)
                    manager.CustomMessagingManager.SendNamedMessage(RoomMessage, id, writer);
            Changed?.Invoke();
        }

        private void ReceiveRoom(ulong sender, FastBufferReader reader)
        {
            if (IsHost || sender != NetworkManager.ServerClientId)
                return;
            reader.ReadValueSafe(out levelIndex);
            reader.ReadValueSafe(out bool inRoom);
            IsInRoom = inRoom;
            if (inRoom && returning)
            {
                returning = false;
                loadingScene = null;
                IsPlaying = false;
                SceneLoader.HideNetworkLoading();
            }
            for (int i = 0; i < GameSession.MAX_PLAYERS; i++)
            {
                reader.ReadValueSafe(out ulong owner);
                reader.ReadValueSafe(out byte character);
                Roster.Set(i, owner, character);
            }
            ReadTeamRoom(reader);
            Changed?.Invoke();
        }
    }
}
