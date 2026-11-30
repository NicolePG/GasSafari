using System;
using System.Collections.Generic;
using GasSafari.Core;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Online
{
    public sealed partial class NetworkCrew
    {
        private const float PoseBlendRate = 20f;
        private readonly List<(int slot, uint generation, AvatarCue cue, float value)> pendingCues =
            new List<(int, uint, AvatarCue, float)>();

        public event Action<float> SuperFartPlayed;
        internal event Action<int, AvatarCue> CuePlayed;

        private void LateUpdate()
        {
            if (!IsSpawned || IsServer)
                return;
            float blend = 1f - Mathf.Exp(-PoseBlendRate * Time.unscaledDeltaTime);
            for (int i = 0; i < roster.Count; i++)
                avatars[i]?.Apply(roster[i], blend);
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
                if (state.Owner == NetworkManager.LocalClientId && localInput != null)
                {
                    localInput.Bind(avatar.Avatar);
                    commands.SetLocalSource(localInput);
                }
            }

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
            CuePlayed?.Invoke(slot, cue);
        }

        private void OnSuperFart(float power)
        {
            byte boardMask = 0;
            for (int i = 0; i < Capacity; i++)
                if (avatars[i]?.IsSeated == true)
                    boardMask |= (byte)(1 << i);

            PlaySuperFart(boardMask, power);
            SuperFartClientRpc(boardMask, power);
        }

        [ClientRpc]
        private void SuperFartClientRpc(byte boardMask, float power)
        {
            if (IsServer)
                return;
            var balance = seats.Controller.Balance;
            Services.TimeController.SlowMotion(balance.superFartSlowMoScale, balance.superFartSlowMoDuration);
            PlaySuperFart(boardMask, power);
        }

        private void PlaySuperFart(byte boardMask, float power)
        {
            for (int i = 0; i < Capacity; i++)
                if ((boardMask & (1 << i)) != 0)
                    avatars[i]?.PlaySuperFart();
            SuperFartPlayed?.Invoke(power);
        }
    }
}
