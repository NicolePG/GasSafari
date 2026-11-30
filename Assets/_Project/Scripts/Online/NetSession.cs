using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GasSafari.Online
{
    public sealed class NetSession : MonoBehaviour
    {
        private static NetSession instance;
        private readonly NetRoomLobby room = new NetRoomLobby();
        private NetRoomConnection connection;
        private NetRoomMonitor monitor;
        private bool hosting;
        private bool previousRunInBackground;

        public event Action Changed;
        public bool IsBusy { get; private set; }
        public string StatusKey { get; private set; }
        public string RoomCode => room.Code;
        public string HostId => room.HostId;
        public string PlayerId => room.PlayerId;
        public int PlayerCount => room.PlayerCount;
        public string PlayerAt(int index) => room.PlayerAt(index);

        public static NetSession GetOrCreate()
        {
            if (instance == null)
                instance = new GameObject(nameof(NetSession)).AddComponent<NetSession>();
            return instance;
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            connection = new NetRoomConnection(gameObject);
        }

        private void OnEnable()
        {
            connection.Manager.OnClientDisconnectCallback += OnClientDisconnected;
            connection.Manager.OnTransportFailure += OnTransportFailed;
        }

        private void OnDisable()
        {
            if (connection.Manager == null)
                return;
            connection.Manager.OnClientDisconnectCallback -= OnClientDisconnected;
            connection.Manager.OnTransportFailure -= OnTransportFailed;
        }

        private void OnDestroy() => monitor?.Cancel();

        public Task CreateAsync() => OpenAsync(true, null);

        public Task JoinAsync(string input)
        {
            if (IsBusy || room.Id != null)
                return Task.CompletedTask;
            string code = OnlineRoomCode.Normalize(input);
            if (code != null)
                return OpenAsync(false, code);
            SetStatus("online.error.code");
            return Task.CompletedTask;
        }

        private async Task OpenAsync(bool create, string code)
        {
            if (IsBusy || room.Id != null)
                return;

            IsBusy = true;
            hosting = create;
            previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true;
            SetStatus("online.connecting");

            string phase = "online.error.services";
            try
            {
                await NetRoomLobby.InitializeAsync();
                phase = "online.error.auth";
                await room.SignInAsync();
                if (create)
                {
                    phase = "online.error.relay";
                    var allocation = await NetRoomConnection.AllocateAsync();
                    string relayCode = await NetRoomConnection.GetCodeAsync(allocation.AllocationId);
                    phase = "online.error.connection";
                    connection.StartHost(allocation);
                    phase = "online.error.lobby";
                    await room.CreateAsync(relayCode, allocation.AllocationId);
                }
                else
                {
                    phase = "online.error.lobby";
                    string relayCode = await room.JoinAsync(code);
                    phase = "online.error.relay";
                    var allocation = await NetRoomConnection.JoinAsync(relayCode);
                    phase = "online.error.connection";
                    await connection.StartClientAsync(allocation);
                    phase = "online.error.lobby";
                    await room.RegisterAllocationAsync(allocation.AllocationId);
                }

                if (!connection.Manager.IsListening || connection.Manager.ShutdownInProgress ||
                    (!create && !connection.Manager.IsConnectedClient))
                {
                    phase = "online.error.connection";
                    throw new InvalidOperationException("NGO disconnected while opening the room.");
                }

                monitor = new NetRoomMonitor(room, hosting, SetStatus, OnTransportFailed);
                IsBusy = false;
                SetStatus("online.connected");
            }
            catch (Exception error)
            {
                string errorKey = LobbyErrorKey(error, phase);
                Report(errorKey, error);
                if (this == null)
                    return;
                bool released = await CleanUpAsync();
                IsBusy = false;
                SetStatus(released ? errorKey : "online.error.cleanup");
            }
        }

        public async Task LeaveAsync(string reason = null)
        {
            if (IsBusy || room.Id == null)
                return;
            IsBusy = true;
            SetStatus("online.leaving");
            bool released = await CleanUpAsync();
            IsBusy = false;
            SetStatus(released ? reason : "online.error.cleanup");
        }

        public void ClearStatus()
        {
            if (!IsBusy && room.Id == null && StatusKey != null)
                SetStatus(null);
        }

        private async Task<bool> CleanUpAsync()
        {
            if (monitor != null)
            {
                await monitor.StopAsync();
                monitor = null;
            }

            bool released = await NetRoomMonitor.ReleaseAsync(room, hosting);
            room.Clear();
            await connection.StopAsync();
            Application.runInBackground = previousRunInBackground;
            return released;
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (!hosting)
                OnTransportFailed();
        }

        private void OnTransportFailed()
        {
            if (!IsBusy && room.Id != null)
                _ = LeaveAsync("online.error.disconnected");
        }

        private void SetStatus(string key)
        {
            StatusKey = key;
            Changed?.Invoke();
        }

        private static string LobbyErrorKey(Exception error, string fallback)
        {
            if (!(error is LobbyServiceException lobbyError))
                return fallback;
            if (lobbyError.Reason == LobbyExceptionReason.LobbyNotFound)
                return "online.error.not_found";
            if (lobbyError.Reason == LobbyExceptionReason.LobbyFull)
                return "online.error.full";
            if (lobbyError.Reason == LobbyExceptionReason.RateLimited)
                return "online.error.rate";
            return fallback;
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        internal static void Report(string key, Exception error)
        {
            string detail = error is RequestFailedException serviceError
                ? $"UGS {serviceError.ErrorCode}: {serviceError.Message}"
                : error.Message;
            Debug.LogWarning($"[NetSession] {key} ({error.GetType().Name}): {detail}");
        }
    }
}
