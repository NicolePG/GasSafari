using System.Collections.Generic;
using GasSafari.Input;
using Unity.Netcode;

namespace GasSafari.Online
{
    public sealed class RaftCommandChannel : NetworkBehaviour
    {
        private readonly Dictionary<ulong, RemoteCommandSource> remoteSources =
            new Dictionary<ulong, RemoteCommandSource>();
        private IPlayerCommandSource localSource;
        private uint sequence;

        public void SetLocalSource(IPlayerCommandSource source) => localSource = source;

        public RemoteCommandSource GetRemoteSource(ulong clientId)
        {
            if (!IsSpawned || !IsServer || clientId == Unity.Netcode.NetworkManager.ServerClientId ||
                !NetworkManager.ConnectedClients.ContainsKey(clientId))
                return null;

            if (!remoteSources.TryGetValue(clientId, out var source))
            {
                source = new RemoteCommandSource();
                remoteSources.Add(clientId, source);
            }
            return source;
        }

        public override void OnNetworkSpawn()
        {
            NetworkManager.NetworkTickSystem.Tick += OnNetworkTick;
            if (IsServer)
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        public override void OnNetworkDespawn()
        {
            NetworkManager.NetworkTickSystem.Tick -= OnNetworkTick;
            if (IsServer)
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            foreach (var source in remoteSources.Values)
                source.ClearHeldInput();
            remoteSources.Clear();
            localSource = null;
            sequence = 0;
        }

        private void OnNetworkTick()
        {
            if (IsServer)
            {
                double now = NetworkManager.ServerTime.Time;
                foreach (var source in remoteSources.Values)
                    source.Expire(now);
            }
            else if (localSource != null)
            {
                SubmitCommandServerRpc(++sequence, localSource.Current);
            }
        }

        [ServerRpc(RequireOwnership = false, Delivery = RpcDelivery.Unreliable)]
        private void SubmitCommandServerRpc(uint packetSequence, PlayerCommand command, ServerRpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            var source = GetRemoteSource(sender);
            if (source == null)
                return;

            double rttSeconds = NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(sender) / 1000d;
            source.Accept(packetSequence, command, NetworkManager.ServerTime.Time, rttSeconds);
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (remoteSources.Remove(clientId, out var source))
                source.ClearHeldInput();
        }
    }
}
