using System;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace GasSafari.Online
{
    public static class LobbyDnsRetry
    {
        public const string ErrorKey = "online.error.lobby_dns";
        private const int DelayMilliseconds = 1000;

        public static bool IsResolutionFailure(Exception error)
        {
            while (error != null)
            {
                if (error is SocketException socket &&
                    (socket.SocketErrorCode == SocketError.HostNotFound ||
                    socket.SocketErrorCode == SocketError.TryAgain ||
                    socket.SocketErrorCode == SocketError.NoData))
                    return true;

                // UnityWebRequest can pass the resolver's text through the Lobby SDK without a SocketException.
                var message = error.Message;
                if (message.IndexOf("Cannot resolve destination host", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("Could not resolve host", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                error = error.InnerException;
            }
            return false;
        }

        public static async Task<T> RunAsync<T>(Func<Task<T>> request, Action onRetry)
        {
            try
            {
                return await request();
            }
            catch (Exception error) when (IsResolutionFailure(error))
            {
                onRetry();
                await Task.Delay(DelayMilliseconds);
                return await request();
            }
        }
    }
}
