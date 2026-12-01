using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed class NetRoomConnection
    {
        private const string Protocol = "dtls";
        private const int ConnectTimeoutSeconds = 15;
        private readonly NetworkManager manager;
        private readonly UnityTransport transport;

        public NetworkManager Manager => manager;

        public NetRoomConnection(GameObject root)
        {
            transport = root.AddComponent<UnityTransport>();
            manager = root.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                ProtocolVersion = 5,
                TickRate = 50,
                ClientConnectionBufferTimeout = ConnectTimeoutSeconds,
                ConnectionApproval = true,
                EnableSceneManagement = true,
                ForceSamePrefabs = true
            };
            var prefab = Progression.GameCatalog.Instance?.NetworkRaftPrefab;
            if (prefab != null)
                manager.AddNetworkPrefab(prefab);
        }

        public static Task<Allocation> AllocateAsync() =>
            RelayService.Instance.CreateAllocationAsync(NetRoomLobby.Capacity - 1);

        public static Task<string> GetCodeAsync(Guid allocationId) =>
            RelayService.Instance.GetJoinCodeAsync(allocationId);

        public static Task<JoinAllocation> JoinAsync(string code) =>
            RelayService.Instance.JoinAllocationAsync(code);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void SetTrialDelay(int delayMs) => transport.SetDebugSimulatorParameters(delayMs, 0, delayMs > 0 ? 2 : 0);
#endif

        public void StartHost(Allocation allocation)
        {
            transport.SetRelayServerData(new RelayServerData(allocation, Protocol));
            if (!manager.StartHost())
                throw new InvalidOperationException("NGO could not start the host.");
        }

        public async Task StartClientAsync(JoinAllocation allocation)
        {
            transport.SetRelayServerData(new RelayServerData(allocation, Protocol));
            if (!manager.StartClient())
                throw new InvalidOperationException("NGO could not start the client.");
            manager.NetworkTimeSystem.ServerBufferSec = 0d;

            float deadline = Time.realtimeSinceStartup + ConnectTimeoutSeconds;
            while (manager != null && manager.IsListening && !manager.ShutdownInProgress)
            {
                if (manager.IsConnectedClient)
                    return;
                if (Time.realtimeSinceStartup >= deadline)
                    throw new TimeoutException("Relay/NGO connection confirmation timed out.");
                await Task.Delay(100);
            }
            throw new InvalidOperationException("NGO stopped before confirming the connection.");
        }

        public async Task StopAsync()
        {
            if (manager == null)
                return;
            if (manager.IsListening && !manager.ShutdownInProgress)
                manager.Shutdown();
            while (manager != null && manager.ShutdownInProgress)
                await Task.Yield();
        }
    }
}
