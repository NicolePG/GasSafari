using GasSafari.Level;
using GasSafari.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed partial class OnlineMatch
    {
        private const string StateMessage = "gas.story.state";
        private const string ResultsMessage = "gas.story.results";
        private const int StateSamplesPerSecond = 10;

        private void AttachRoundMessages()
        {
            var messaging = manager.CustomMessagingManager;
            messaging.RegisterNamedMessageHandler(StateMessage, ReceiveRoundState);
            messaging.RegisterNamedMessageHandler(ResultsMessage, ReceiveResults);
            manager.NetworkTickSystem.Tick += SendRoundState;
        }

        private void DetachRoundMessages()
        {
            if (manager.NetworkTickSystem != null)
                manager.NetworkTickSystem.Tick -= SendRoundState;
            var messaging = manager.CustomMessagingManager;
            messaging?.UnregisterNamedMessageHandler(StateMessage);
            messaging?.UnregisterNamedMessageHandler(ResultsMessage);
        }

        private void SendRoundState()
        {
            if (!IsHost || returning || round == null || !round.HasRaft ||
                manager.ConnectedClientsIds.Count < 2 ||
                manager.ServerTime.Tick % (manager.NetworkConfig.TickRate / StateSamplesPerSecond) != 0)
                return;
            var writer = new FastBufferWriter(256, Allocator.Temp, 65536);
            try
            {
                writer.WriteValueSafe(round.SceneIndex);
                writer.WriteValueSafe(round.IsTeamRace);
                round.WriteState(ref writer);
                SendToGuests(StateMessage, writer);
            }
            finally
            {
                writer.Dispose();
            }
        }

        private void ReceiveRoundState(ulong sender, FastBufferReader reader)
        {
            if (!ReadSceneIndex(sender, ref reader))
                return;
            reader.ReadValueSafe(out bool teamRace);
            if (teamRace && !round.IsTeamRace)
                PromoteRoundToTeam();
            round.ApplyState(ref reader);
            if (round.HasRaft && loadingScene != null)
            {
                loadingScene = null;
                SceneLoader.HideNetworkLoading();
            }
        }

        private void SendResults(LevelResults results)
        {
            var snapshot = new OnlineResultsSnapshot(results);
            using var writer = new FastBufferWriter(1024, Allocator.Temp, 16384);
            writer.WriteValueSafe(round.SceneIndex);
            writer.WriteValueSafe(JsonUtility.ToJson(snapshot), oneByteChars: true);
            SendToGuests(ResultsMessage, writer);
        }

        private void ReceiveResults(ulong sender, FastBufferReader reader)
        {
            if (!ReadSceneIndex(sender, ref reader))
                return;
            reader.ReadValueSafe(out string payload, oneByteChars: true);
            round.ApplyResults(JsonUtility.FromJson<OnlineResultsSnapshot>(payload).ToResults());
        }

        private bool ReadSceneIndex(ulong sender, ref FastBufferReader reader)
        {
            if (IsHost || sender != NetworkManager.ServerClientId || round == null || returning)
                return false;
            reader.ReadValueSafe(out int sceneIndex);
            return sceneIndex == round.SceneIndex;
        }

        private void SendToGuests(string key, FastBufferWriter writer)
        {
            foreach (ulong id in manager.ConnectedClientsIds)
                if (id != NetworkManager.ServerClientId)
                    manager.CustomMessagingManager.SendNamedMessage(key, id, writer,
                        NetworkDelivery.ReliableFragmentedSequenced);
        }
    }
}
