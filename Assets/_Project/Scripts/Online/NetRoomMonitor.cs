using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Lobbies;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed class NetRoomMonitor
    {
        private const int RefreshSeconds = 3;
        private const int HeartbeatSeconds = 15;
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private readonly Task maintenance;

        public NetRoomMonitor(NetRoomLobby room, bool hosting, Action<string> update, Action disconnected)
        {
            maintenance = MaintainAsync(room, hosting, update, disconnected, cancellation.Token);
        }

        public void Cancel() => cancellation.Cancel();

        public async Task StopAsync()
        {
            Cancel();
            await maintenance;
            cancellation.Dispose();
        }

        private static async Task MaintainAsync(NetRoomLobby room, bool hosting, Action<string> update,
            Action disconnected, CancellationToken token)
        {
            float nextHeartbeat = Time.realtimeSinceStartup + HeartbeatSeconds;
            bool closed = false;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(RefreshSeconds), token);
                    try
                    {
                        if (hosting && Time.realtimeSinceStartup >= nextHeartbeat)
                        {
                            await room.HeartbeatAsync();
                            nextHeartbeat = Time.realtimeSinceStartup + HeartbeatSeconds;
                        }

                        if (!token.IsCancellationRequested && !await room.RefreshAsync())
                        {
                            closed = true;
                            break;
                        }
                        if (!token.IsCancellationRequested)
                            update("online.connected");
                    }
                    catch (LobbyServiceException error) when (NetRoomLobby.RoomEnded(error))
                    {
                        closed = true;
                        break;
                    }
                    catch (Exception error)
                    {
                        if (token.IsCancellationRequested)
                            break;
                        NetSession.Report("online.error.refresh", error);
                        update("online.error.refresh");
                    }
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }

            if (closed && !token.IsCancellationRequested)
                disconnected();
        }

        public static async Task<bool> ReleaseAsync(NetRoomLobby room, bool hosting)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    await room.ReleaseAsync(hosting);
                    return true;
                }
                catch (Exception error)
                {
                    NetSession.Report("online.error.cleanup", error);
                    if (attempt == 0)
                        await Task.Delay(1500);
                }
            }
            return false;
        }
    }
}
