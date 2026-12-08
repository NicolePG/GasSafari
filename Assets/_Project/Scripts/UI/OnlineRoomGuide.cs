using GasSafari.Online;

namespace GasSafari.UI
{
    // PV-83: qué tiene que hacer cada uno en la sala online (anfitrión, invitado o todavía sin sala).
    public static class OnlineRoomGuide
    {
        public const string EntryKey = "online.guide.entry";
        public const string JoinKey = "online.guide.join";
        public const string HostKey = "online.guide.host";
        public const string GuestKey = "online.guide.guest";

        public static string Key(bool inRoom, bool isHost, bool allowCreate)
        {
            if (!inRoom)
                return allowCreate ? EntryKey : JoinKey;
            return isHost ? HostKey : GuestKey;
        }

        // Personas conectadas o entrando; los cupos vacíos y los bots no cuentan.
        public static int Humans(OnlineRoster roster)
        {
            int count = 0;
            for (int seat = 0; seat < NetRoomLobby.Capacity; seat++)
            {
                ulong owner = roster.OwnerAt(seat);
                if (owner != OnlineRoster.EmptyOwner && owner != OnlineRoster.BotOwner)
                    count++;
            }
            return count;
        }
    }
}
