using System;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Team;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Online
{
    [RequireComponent(typeof(NetworkRaft), typeof(RaftSeats), typeof(RaftCommandChannel))]
    public sealed partial class NetworkCrew : NetworkBehaviour
    {
        private const int Capacity = GameSession.MAX_PLAYERS;
        private const ulong BotOwner = OnlineRoster.BotOwner;
        internal event Action CrewChanged;
        internal event Action<float> TeamChargeChanged;
        private readonly NetworkAvatar[] avatars = new NetworkAvatar[Capacity];
        private readonly uint[] generations = new uint[Capacity];
        private readonly NetworkVariable<byte> teamCharge = new NetworkVariable<byte>();
        private NetworkList<NetworkAvatarState> roster;
        private GameCatalog catalog;
        private RaftSeats seats;
        private RaftCommandChannel commands;
        private SyncDetector sync;
        private TeamMeter meter;
        private SuperFartController superFart;
        private NetworkCommandInput localInput;
        private bool matchCrew;
        private int replicaInputSeat = -1;

        public float TeamCharge => IsServer ? meter.Normalized : teamCharge.Value / (float)byte.MaxValue;
        public int LocalSeat => IsSpawned ? FindSeat(NetworkManager.LocalClientId) : -1;
        public PlayerAvatar GetAvatar(int seat) => avatars[seat]?.Avatar;

        private void Awake()
        {
            roster = new NetworkList<NetworkAvatarState>();
            catalog = GameCatalog.Instance;
            seats = GetComponent<RaftSeats>();
            commands = GetComponent<RaftCommandChannel>();
            sync = GetComponent<SyncDetector>();
            meter = GetComponent<TeamMeter>();
            superFart = GetComponent<SuperFartController>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                for (int i = 0; i < Capacity; i++)
                {
                    var empty = new NetworkAvatarState { Generation = generations[i] };
                    if (i >= roster.Count)
                        roster.Add(empty);
                    else
                        roster[i] = empty;
                }
                NetworkManager.OnClientDisconnectCallback += ReleaseSeat;
                NetworkManager.NetworkTickSystem.Tick += PublishRoster;
                superFart.SetNetworkClock(() => NetworkManager.ServerTime.Time, SuperFartLeadSeconds);
                superFart.LaunchScheduled += OnSuperFartScheduled;
                superFart.Launched += OnSuperFart;
                GameEvents.OnRaftImpact += OnRumbleImpact;
                return;
            }

            teamCharge.OnValueChanged += OnTeamChargeChanged;
            roster.OnListChanged += OnRosterChanged;
            for (int i = 0; i < roster.Count; i++)
                ApplyRosterEntry(i);
            NetSession.CurrentMatch?.AttachReplica(this);
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
            {
                NetworkManager.OnClientDisconnectCallback -= ReleaseSeat;
                NetworkManager.NetworkTickSystem.Tick -= PublishRoster;
                superFart.SetNetworkClock(null);
                superFart.LaunchScheduled -= OnSuperFartScheduled;
                superFart.Launched -= OnSuperFart;
                GameEvents.OnRaftImpact -= OnRumbleImpact;
                for (int i = 0; i < roster.Count; i++)
                    RemoveAvatar(i);
            }
            else
            {
                teamCharge.OnValueChanged -= OnTeamChargeChanged;
                roster.OnListChanged -= OnRosterChanged;
                for (int i = 0; i < Capacity; i++)
                    RemoveAvatar(i);
            }
            pendingCues.Clear();
            scheduledSuperFartAt = double.PositiveInfinity;
            localInput = null;
            replicaInputSeat = -1;
            matchCrew = false;
        }

        public bool RequestSeat(CharacterData character, IPlayerCommandSource source)
        {
            if (!IsSpawned || source == null || LocalSeat >= 0)
                return false;
            int index = Array.IndexOf(catalog.characters, character);
            if (index < 0 || index >= byte.MaxValue)
                return false;

            byte selection = (byte)(index + 1);
            localInput = new NetworkCommandInput(source);
            if (IsServer)
                return AssignSeat(NetworkManager.LocalClientId, selection, localInput);

            SelectCharacterServerRpc(selection);
            return true;
        }

        public bool AddBot(CharacterData character)
        {
            if (!IsSpawned || !IsServer)
                return false;
            int index = Array.IndexOf(catalog.characters, character);
            return index >= 0 && index < byte.MaxValue && AssignSeat(BotOwner, (byte)(index + 1), null);
        }

        public bool IsCharacterTaken(CharacterData character)
        {
            int index = Array.IndexOf(catalog.characters, character);
            for (int i = 0; index >= 0 && i < roster.Count; i++)
                if (roster[i].Character == index + 1)
                    return true;
            return false;
        }

        [ServerRpc(RequireOwnership = false)]
        private void SelectCharacterServerRpc(byte character, ServerRpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            var source = commands.GetRemoteSource(sender);
            if (source != null)
                AssignSeat(sender, character, source);
        }

        internal bool AssignMatchSeat(int seat, ulong owner, byte character, IPlayerCommandSource source)
        {
            if (!IsServer || !IsSpawned)
                return false;
            matchCrew = true;
            var input = owner == NetworkManager.LocalClientId && source != null ? new NetworkCommandInput(source) : source;
            return AssignSeat(owner, character, input, seat);
        }

        internal void BindReplicaInput(IPlayerCommandSource source)
        {
            int seat = LocalSeat;
            if (IsServer || source == null)
                return;
            localInput = new NetworkCommandInput(source);
            if (seat >= 0)
                UpdateReplicaInput(seat, true);
        }

        private bool AssignSeat(ulong owner, byte selection, IPlayerCommandSource source, int slot = -1)
        {
            var character = selection > 0 && selection <= catalog.characters.Length
                ? catalog.characters[selection - 1] : null;
            if (character == null || character.prefab == null || (owner != BotOwner && FindSeat(owner) >= 0) ||
                IsCharacterTaken(character))
                return false;
            if (slot < 0)
                slot = FindEmptySeat();
            if (slot < 0 || roster[slot].Occupied)
                return false;

            uint generation = ++generations[slot];
            var state = new NetworkAvatarState { Character = selection, Owner = owner, Generation = generation };
            Color color = catalog.playerPalette.Get(slot);
            var avatar = avatars[slot] = new NetworkAvatar(character, color, seats, true);
            int aboard = seats.Seats.Count;
            avatar.Sit(seats.FindFreeAngle(seats.GetStartAngles(aboard + 1)[aboard]));
            if (owner == BotOwner)
                source = AttachMatchBot(slot, avatar);
            SetAuthorityInput(avatar, source, false);
            avatar.Cue += (cue, value) => SendCue(slot, generation, cue, value);
            avatar.Sample(ref state);
            roster[slot] = state;
            return true;
        }

        private void ReleaseSeat(ulong clientId)
        {
            if (matchCrew)
                return;
            int slot = FindSeat(clientId);
            if (slot < 0)
                return;
            RemoveAvatar(slot);
            roster[slot] = new NetworkAvatarState { Generation = generations[slot] };
            CrewChanged?.Invoke();
        }

        private void RemoveAvatar(int slot)
        {
            var avatar = avatars[slot];
            if (avatar == null)
                return;
            if (IsServer)
            {
                superFart.RemoveParticipant(avatar.Avatar);
                sync.RemoveMember(avatar.Thruster);
            }
            avatar.Despawn();
            avatars[slot] = null;
        }

        private int FindSeat(ulong owner)
        {
            for (int i = 0; i < roster.Count; i++)
                if (roster[i].Occupied && roster[i].Owner == owner)
                    return i;
            return -1;
        }

        private int FindEmptySeat()
        {
            for (int i = 0; i < roster.Count; i++)
                if (!roster[i].Occupied)
                    return i;
            return -1;
        }

        private void OnTeamChargeChanged(byte previous, byte current) =>
            TeamChargeChanged?.Invoke(TeamCharge);

        private void PublishRoster()
        {
            teamCharge.Value = NetworkAvatarState.EncodeFraction(meter.Normalized);
            for (int i = 0; i < roster.Count; i++)
            {
                var avatar = avatars[i];
                if (avatar == null)
                    continue;
                var next = roster[i];
                avatar.Sample(ref next);
                if (!next.Equals(roster[i]))
                    roster[i] = next;
            }
        }
    }
}
