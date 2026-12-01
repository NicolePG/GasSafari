using GasSafari.Bots;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Level;
using UnityEngine;

namespace GasSafari.Online
{
    public sealed partial class NetworkCrew
    {
        internal bool ChangeMatchControl(int slot, ulong owner)
        {
            if (!IsServer || !matchCrew || avatars[slot] == null)
                return false;

            var avatar = avatars[slot];
            IPlayerCommandSource source;
            if (owner == BotOwner)
                source = AttachMatchBot(slot, avatar);
            else
            {
                source = commands.GetRemoteSource(owner);
                if (source == null)
                    return false;
                if (avatar.Avatar.TryGetComponent<BotBrain>(out var brain))
                    brain.enabled = false;
            }

            SetAuthorityInput(avatar, source, true);
            var state = roster[slot];
            state.Owner = owner;
            roster[slot] = state;
            CrewChanged?.Invoke();
            return true;
        }

        private static IPlayerCommandSource AttachMatchBot(int slot, NetworkAvatar avatar)
        {
            var player = avatar.Avatar;
            return RaftSpawner.AttachBot(player, new PlayerSlot(slot, player.PlayerColor, null, null)
                { IsBot = true, Character = player.Character }).Source;
        }

        private void SetAuthorityInput(NetworkAvatar avatar, IPlayerCommandSource source, bool preserveCounters)
        {
            avatar.Thruster.Delivery.SyncDelay = null;
            if (source is RemoteCommandSource remote)
                avatar.Thruster.Delivery.SyncDelay = () => Mathf.Clamp(
                    (float)(NetworkManager.ServerTime.Time - remote.EstimatedInputTime),
                    0f, (float)RemoteCommandSource.InputTimeoutSeconds);
            avatar.Avatar.SetCommandSource(preserveCounters
                ? new NetworkCommandInput(source, avatar.Avatar.Command) : source);
        }

        private bool UpdateReplicaInput(int slot, bool isLocal)
        {
            if (isLocal && localInput != null && replicaInputSeat != slot && avatars[slot] != null)
            {
                replicaInputSeat = slot;
                localInput.Bind(avatars[slot].Avatar);
                commands.SetLocalSource(localInput);
                return true;
            }
            if (!isLocal && replicaInputSeat == slot)
            {
                replicaInputSeat = -1;
                commands.SetLocalSource(null);
                return true;
            }
            return false;
        }
    }
}
