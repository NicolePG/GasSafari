using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed class NetRoomLobby
    {
        public const int Capacity = 4;
        private const string RelayCodeKey = "relay";
        private const string ProfileArgument = "-gasSafariProfile";
        private string RejoinPreference => "gasSafari.online.rejoin." + playerId;

        private Lobby lobby;
        private string originalHost;
        private string playerId;

        public string Code => lobby?.LobbyCode;
        public string HostId => lobby?.HostId;
        public string PlayerId => playerId;
        public string Id => lobby?.Id;
        public int PlayerCount => lobby?.Players?.Count ?? 0;
        public string PlayerAt(int index) => lobby.Players[index].Id;

        public static Task InitializeAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Initialized)
                return Task.CompletedTask;

            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, ProfileArgument);
            string profile = Application.isEditor ? "gassafari-editor" : "default";
            if (index >= 0 && index + 1 < args.Length)
                profile = args[index + 1];

            var options = new InitializationOptions().SetProfile(profile);
            return UnityServices.InitializeAsync(options);
        }

        public async Task SignInAsync()
        {
            var authentication = AuthenticationService.Instance;
            if (!authentication.IsAuthorized)
                await authentication.SignInAnonymouslyAsync();
            playerId = authentication.PlayerId;
        }

        public async Task CreateAsync(string relayCode, Guid allocationId, Action onDnsRetry)
        {
            var options = new CreateLobbyOptions
            {
                IsPrivate = true,
                Data = new Dictionary<string, DataObject>
                {
                    { RelayCodeKey, new DataObject(DataObject.VisibilityOptions.Member, relayCode) }
                },
                Player = new Player(id: playerId, allocationId: allocationId.ToString())
            };
            lobby = await LobbyDnsRetry.RunAsync(
                () => LobbyService.Instance.CreateLobbyAsync("Gas Safari", Capacity, options), onDnsRetry);
            originalHost = lobby.HostId;
        }

        public async Task<string> JoinAsync(string code, Action onDnsRetry)
        {
            var previous = ReadRejoinTicket(code, RejoinPreference);
            if (previous.Length == 3 && previous[1].Length != 0)
            {
                try
                {
                    lobby = await LobbyDnsRetry.RunAsync(
                        () => LobbyService.Instance.ReconnectToLobbyAsync(previous[1]), onDnsRetry);
                }
                catch (LobbyServiceException error) when (RoomEnded(error) || error.Reason == LobbyExceptionReason.Forbidden)
                {
                    lobby = null;
                }
            }
            if (lobby == null)
                lobby = await LobbyDnsRetry.RunAsync(() => LobbyService.Instance.JoinLobbyByCodeAsync(code), onDnsRetry);
            originalHost = lobby.HostId;
            if (lobby.Data != null && lobby.Data.TryGetValue(RelayCodeKey, out var data)
                && !string.IsNullOrEmpty(data.Value))
                return data.Value;

            throw new InvalidOperationException("Lobby is missing its Relay join code.");
        }

        public byte[] GetRejoinPayload(string code, bool relayTrial)
        {
            string key = relayTrial ? RejoinPreference + ".relay" : RejoinPreference;
            var previous = ReadRejoinTicket(code, key);
            string lobbyId = Id ?? string.Empty;
            if (previous.Length == 3 && previous[1] == lobbyId && Guid.TryParseExact(previous[2], "N", out var ticket))
                return ticket.ToByteArray();

            ticket = Guid.NewGuid();
            PlayerPrefs.SetString(key, $"{code}|{lobbyId}|{ticket:N}");
            PlayerPrefs.Save();
            return ticket.ToByteArray();
        }

        private static string[] ReadRejoinTicket(string code, string key)
        {
            var fields = PlayerPrefs.GetString(key).Split('|');
            return fields.Length == 3 && fields[0] == code ? fields : Array.Empty<string>();
        }

        public async Task RegisterAllocationAsync(Guid allocationId, Action onDnsRetry)
        {
            var options = new UpdatePlayerOptions { AllocationId = allocationId.ToString() };
            lobby = await LobbyDnsRetry.RunAsync(
                () => LobbyService.Instance.UpdatePlayerAsync(lobby.Id, playerId, options), onDnsRetry);
        }

        public Task HeartbeatAsync() => LobbyService.Instance.SendHeartbeatPingAsync(lobby.Id);

        public async Task<bool> RefreshAsync()
        {
            lobby = await LobbyService.Instance.GetLobbyAsync(lobby.Id);
            return lobby.HostId == originalHost && lobby.Players.Exists(player => player.Id == playerId);
        }

        public async Task ReleaseAsync(bool hosting)
        {
            if (lobby == null)
                return;

            try
            {
                if (hosting)
                    await LobbyService.Instance.DeleteLobbyAsync(lobby.Id);
                else
                    await LobbyService.Instance.RemovePlayerAsync(lobby.Id, playerId);
            }
            catch (LobbyServiceException error) when (RoomEnded(error))
            {
            }
        }

        public void Clear()
        {
            lobby = null;
            originalHost = null;
        }

        public static bool RoomEnded(LobbyServiceException error) =>
            error.Reason == LobbyExceptionReason.LobbyNotFound ||
            error.Reason == LobbyExceptionReason.PlayerNotFound;
    }
}
