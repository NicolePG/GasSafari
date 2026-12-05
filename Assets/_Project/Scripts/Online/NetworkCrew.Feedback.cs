using System;
using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Raft;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Online
{
    public sealed partial class NetworkCrew
    {
        private const float PoseBlendRate = 20f;
        private const double SuperFartLeadSeconds = 0.35d;
        private readonly List<(int slot, uint generation, AvatarCue cue, float value)> pendingCues =
            new List<(int, uint, AvatarCue, float)>();
        private double scheduledSuperFartAt = double.PositiveInfinity;
        private byte scheduledSuperFartMask;
        private float scheduledSuperFartPower;
        private GamepadRumble rumble;
        private PlayerSlot rumblePlayer;

        public event Action<float> SuperFartPlayed;
        internal event Action<int, AvatarCue> CuePlayed;

        internal void BindRumble(GamepadRumble feedback, PlayerSlot localPlayer)
        {
            rumble = feedback;
            rumblePlayer = localPlayer;
        }

        private void OnRumbleImpact(RaftController raft, float speed)
        {
            if (raft != seats.Controller || speed < GamepadRumble.ImpactThreshold)
                return;
            PlayRumbleImpact(speed);
            RumbleImpactClientRpc(speed);
        }

        [ClientRpc(Delivery = RpcDelivery.Unreliable)]
        private void RumbleImpactClientRpc(float speed)
        {
            if (!IsServer)
                PlayRumbleImpact(speed);
        }

        private void PlayRumbleImpact(float speed)
        {
            int seat = LocalSeat;
            if (seat >= 0 && avatars[seat]?.IsSeated == true && rumble != null)
                rumble.Impact(rumblePlayer, speed);
        }

        private void PlayBurstRumble(int slot, AvatarCue cue)
        {
            if (cue == AvatarCue.Blast && slot == LocalSeat && rumble != null)
                rumble.Burst(rumblePlayer);
        }

        private void LateUpdate()
        {
            if (!IsSpawned || IsServer)
                return;
            float blend = 1f - Mathf.Exp(-PoseBlendRate * Time.unscaledDeltaTime);
            for (int i = 0; i < roster.Count; i++)
                avatars[i]?.Apply(roster[i], blend);
            if (NetworkManager.ServerTime.Time >= scheduledSuperFartAt)
            {
                scheduledSuperFartAt = double.PositiveInfinity;
                var balance = seats.Controller.Balance;
                Services.TimeController.SlowMotion(balance.superFartSlowMoScale, balance.superFartSlowMoDuration);
                PlaySuperFart(scheduledSuperFartMask, scheduledSuperFartPower);
            }
        }

        private void OnRosterChanged(NetworkListEvent<NetworkAvatarState> change)
        {
            if (change.Type == NetworkListEvent<NetworkAvatarState>.EventType.Value)
                ApplyRosterEntry(change.Index);
            else if (change.Type == NetworkListEvent<NetworkAvatarState>.EventType.Add)
                ApplyRosterEntry(roster.Count - 1);
        }

        private void ApplyRosterEntry(int slot)
        {
            var state = roster[slot];
            bool removed = avatars[slot] != null && (!state.Occupied || generations[slot] != state.Generation);
            if (removed)
                RemoveAvatar(slot);

            bool changed = removed || (state.Occupied && avatars[slot] == null);
            generations[slot] = state.Generation;
            if (state.Occupied && avatars[slot] == null)
            {
                var character = catalog.characters[state.Character - 1];
                var avatar = avatars[slot] = new NetworkAvatar(character, catalog.playerPalette.Get(slot), seats, false);
                avatar.Apply(state, 1f);
            }

            changed |= UpdateReplicaInput(slot, state.Occupied && state.Owner == NetworkManager.LocalClientId);
            if (changed)
                CrewChanged?.Invoke();
            for (int i = 0; i < pendingCues.Count; i++)
            {
                var item = pendingCues[i];
                if (item.slot != slot || item.generation > state.Generation)
                    continue;
                if (item.generation == state.Generation && state.Occupied)
                    PlayCue(slot, item.cue, item.value);
                pendingCues.RemoveAt(i--);
            }
        }

        private void SendCue(int slot, uint generation, AvatarCue cue, float value)
        {
            PlayBurstRumble(slot, cue);
            CuePlayed?.Invoke(slot, cue);
            AvatarCueClientRpc(slot, generation, cue, value);
        }

        [ClientRpc]
        private void AvatarCueClientRpc(int slot, uint generation, AvatarCue cue, float value)
        {
            if (IsServer)
                return;
            var state = roster[slot];
            if (state.Generation == generation && state.Occupied)
                PlayCue(slot, cue, value);
            else if (state.Generation < generation)
                pendingCues.Add((slot, generation, cue, value));
        }

        private void PlayCue(int slot, AvatarCue cue, float value)
        {
            avatars[slot].Play(cue, value);
            PlayBurstRumble(slot, cue);
            CuePlayed?.Invoke(slot, cue);
        }

        private void OnSuperFartScheduled(float power, double launchAt)
        {
            byte boardMask = 0;
            for (int i = 0; i < Capacity; i++)
                if (avatars[i]?.IsSeated == true)
                    boardMask |= (byte)(1 << i);

            scheduledSuperFartMask = boardMask;
            ScheduleSuperFartClientRpc(boardMask, power, launchAt);
        }

        private void OnSuperFart(float power) => PlaySuperFart(scheduledSuperFartMask, power);

        [ClientRpc]
        private void ScheduleSuperFartClientRpc(byte boardMask, float power, double launchAt)
        {
            if (IsServer)
                return;
            scheduledSuperFartMask = boardMask;
            scheduledSuperFartPower = power;
            scheduledSuperFartAt = launchAt;
        }

        private void PlaySuperFart(byte boardMask, float power)
        {
            int localSeat = LocalSeat;
            if (localSeat >= 0 && (boardMask & (1 << localSeat)) != 0 && rumble != null)
                rumble.SuperFart(rumblePlayer);
            for (int i = 0; i < Capacity; i++)
                if ((boardMask & (1 << i)) != 0)
                    avatars[i]?.PlaySuperFart();
            if (!IsServer)
                GasSafari.UI.SuperFartFlash.ShowReplica();
            SuperFartPlayed?.Invoke(power);
        }
    }
}
