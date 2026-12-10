using System;
using System.Diagnostics;
using System.Threading.Tasks;
using GasSafari.UI;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GasSafari.Online
{
    public sealed class NetSession : MonoBehaviour
    {
        internal const string HostConnectionLostKey = "online.error.host_connection_lost";
        private static NetSession instance;
        private readonly NetRoomLobby room = new NetRoomLobby();
        private NetRoomConnection connection;
        private NetRoomMonitor monitor;
        private bool hosting;
        private string trialRoomCode;
        private bool previousRunInBackground;

        internal static OnlineMatch CurrentMatch => instance != null ? instance.Match : null;
        internal OnlineMatch Match { get; private set; }
        public event Action Changed;
        public bool IsBusy { get; private set; }
        public string StatusKey { get; private set; }
        public string RoomCode => room.Code ?? trialRoomCode;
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
            Match = new OnlineMatch(connection.Manager, Progression.GameCatalog.Instance, () => _ = LeaveAsync());
            Match.LoadFailed += () => SetStatus("online.error.scene");
            Match.Changed += () => Changed?.Invoke();
            connection.Manager.ConnectionApprovalCallback = (request, response) =>
            {
                response.Approved = Match.Approve(request.ClientNetworkId, request.Payload);
                response.CreatePlayerObject = false;
                if (!response.Approved && !Match.IsInRoom)
                    response.Reason = OnlineMatch.RoundInProgressKey;
            };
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
            if (IsBusy || RoomCode != null)
                return Task.CompletedTask;
            string code = OnlineRoomCode.Normalize(input);
            if (code != null)
                return OpenAsync(false, code);
            SetStatus("online.error.code");
            return Task.CompletedTask;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal Task OpenRelayTrialAsync(string relayCode = null) => OpenAsync(relayCode == null, relayCode, true);
        internal void SetTrialDelay(int delayMs) => connection.SetTrialDelay(delayMs);
#endif

        private async Task OpenAsync(bool create, string code, bool relayTrial = false)
        {
            if (IsBusy || RoomCode != null)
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
                    Match.Attach();
                    if (relayTrial)
                        trialRoomCode = relayCode;
                    else
                    {
                        phase = "online.error.lobby";
                        await room.CreateAsync(relayCode, allocation.AllocationId, ShowLobbyDnsRetry);
                    }
                }
                else
                {
                    phase = "online.error.lobby";
                    string relayCode = relayTrial ? code : await room.JoinAsync(code, ShowLobbyDnsRetry);
                    phase = "online.error.relay";
                    var allocation = await NetRoomConnection.JoinAsync(relayCode);
                    phase = "online.error.connection";
                    connection.Manager.NetworkConfig.ConnectionData = room.GetRejoinPayload(code, relayTrial);
                    var connecting = connection.StartClientAsync(allocation);
                    if (connection.Manager.IsListening)
                        Match.Attach();
                    await connecting;
                    Match.RequestRoom();
                    if (relayTrial)
                        trialRoomCode = code;
                    else
                    {
                        phase = "online.error.lobby";
                        await room.RegisterAllocationAsync(allocation.AllocationId, ShowLobbyDnsRetry);
                    }
                }

                if (!connection.Manager.IsListening || connection.Manager.ShutdownInProgress ||
                    (!create && !connection.Manager.IsConnectedClient))
                {
                    phase = "online.error.connection";
                    throw new InvalidOperationException("NGO disconnected while opening the room.");
                }

                if (!relayTrial)
                    monitor = new NetRoomMonitor(room, hosting, SetStatus, OnTransportFailed);
                IsBusy = false;
                SetStatus("online.connected");
            }
            catch (Exception error)
            {
                string errorKey = LobbyErrorKey(error, phase);
                if (connection.Manager.DisconnectReason == OnlineMatch.RoundInProgressKey)
                    errorKey = OnlineMatch.RoundInProgressKey;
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
            if (IsBusy || RoomCode == null)
                return;
            IsBusy = true;
            SetStatus("online.leaving");
            bool released = await CleanUpAsync(reason);
            IsBusy = false;
            SetStatus(released ? reason : "online.error.cleanup");
        }

        public void ClearStatus()
        {
            if (!IsBusy && RoomCode == null && StatusKey != null)
                SetStatus(null);
        }

        private async Task<bool> CleanUpAsync(string reason = null)
        {
            if (monitor != null)
            {
                await monitor.StopAsync();
                monitor = null;
            }

            bool inLevel = Match.IsPlaying;
            Match.Detach();
            await connection.StopAsync();
            if (inLevel)
            {
                MenuRequest.InitialToastKey = reason;
                Match.ExitToMenu();
            }

            bool released = await NetRoomMonitor.ReleaseAsync(room, hosting);
            room.Clear();
            trialRoomCode = null;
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
            if (!IsBusy && RoomCode != null)
                // PV-86: tras el cartel de derrota el anfitrión cierra la sala; el invitado vuelve al menú sin error.
                _ = LeaveAsync(Level.DefeatWatch.Showing ? null : hosting ? "online.error.disconnected" : HostConnectionLostKey);
        }

        private void SetStatus(string key)
        {
            StatusKey = key;
            Changed?.Invoke();
        }

        private static string LobbyErrorKey(Exception error, string fallback)
        {
            if (fallback == "online.error.lobby" && LobbyDnsRetry.IsResolutionFailure(error))
                return LobbyDnsRetry.ErrorKey;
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

        private void ShowLobbyDnsRetry() => SetStatus("online.lobby_dns_retry");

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
