using System;
using System.Collections.Generic;
using GasSafari.Core;

namespace GasSafari.Online
{
    // NGO client IDs are assigned by the host. Character zero means "choose a character".
    public sealed class OnlineRoster
    {
        public const ulong BotOwner = ulong.MaxValue;
        public const ulong EmptyOwner = ulong.MaxValue - 1;
        private readonly ulong[] owners = new ulong[GameSession.MAX_PLAYERS];
        private readonly byte[] characters = new byte[GameSession.MAX_PLAYERS];
        private readonly Guid[] tickets = new Guid[GameSession.MAX_PLAYERS];
        private readonly ulong[] connecting = new ulong[GameSession.MAX_PLAYERS];

        public OnlineRoster() => Clear();

        public ulong OwnerAt(int seat) => owners[seat];
        public byte CharacterAt(int seat) => characters[seat];

        public int SeatOf(ulong owner) => Array.IndexOf(owners, owner);

        public bool Add(ulong owner)
        {
            if (owner >= EmptyOwner || SeatOf(owner) >= 0)
                return false;
            int seat = FreeSeat();
            if (seat == owners.Length)
                return false;
            owners[seat] = owner;
            return true;
        }

        public void Remove(ulong owner)
        {
            int seat = SeatOf(owner);
            if (seat >= 0)
                ClearSeat(seat);
        }

        public bool ApproveConnection(ulong owner, Guid ticket, bool inRoom, bool canResume)
        {
            if (owner >= EmptyOwner || ticket == Guid.Empty || SeatOf(owner) >= 0 ||
                Array.IndexOf(connecting, owner) >= 0)
                return false;

            int seat = Array.IndexOf(tickets, ticket);
            if (seat >= 0)
            {
                if (!canResume || owners[seat] != BotOwner || connecting[seat] != EmptyOwner)
                    return false;
            }
            else
            {
                if (!inRoom)
                    return false;
                seat = FreeSeat();
                if (seat == owners.Length)
                    return false;
                tickets[seat] = ticket;
            }
            connecting[seat] = owner;
            return true;
        }

        public int ConfirmConnection(ulong owner)
        {
            int seat = Array.IndexOf(connecting, owner);
            if (seat < 0 || owner >= EmptyOwner)
                return -1;
            connecting[seat] = EmptyOwner;
            owners[seat] = owner;
            return seat;
        }

        public int Disconnect(ulong owner, bool keepSeat)
        {
            int pending = Array.IndexOf(connecting, owner);
            if (pending >= 0)
            {
                connecting[pending] = EmptyOwner;
                if (owners[pending] == EmptyOwner)
                    tickets[pending] = Guid.Empty;
            }

            int seat = SeatOf(owner);
            if (seat < 0 || owner >= EmptyOwner)
                return -1;
            if (!keepSeat || tickets[seat] == Guid.Empty || characters[seat] == 0)
            {
                ClearSeat(seat);
                return -1;
            }
            owners[seat] = BotOwner;
            return seat;
        }

        public void ReleaseReservations()
        {
            for (int i = 0; i < owners.Length; i++)
                if (owners[i] == BotOwner)
                    ClearSeat(i);
        }

        public bool Select(ulong owner, byte character, int characterCount)
        {
            int seat = SeatOf(owner);
            if (seat < 0 || owner >= EmptyOwner || character == 0 || character > characterCount)
                return false;
            for (int i = 0; i < characters.Length; i++)
                if (i != seat && characters[i] == character)
                    return false;
            characters[seat] = character;
            return true;
        }

        public bool CanStart(int characterCount)
        {
            if (characterCount < owners.Length || SeatOf(0) < 0)
                return false;
            for (int i = 0; i < owners.Length; i++)
                if (connecting[i] != EmptyOwner || (owners[i] != EmptyOwner && characters[i] == 0))
                    return false;
            return true;
        }

        public byte[] Lineup(int characterCount)
        {
            if (!CanStart(characterCount))
                throw new InvalidOperationException("The room is not ready.");
            var lineup = (byte[])characters.Clone();
            var taken = new HashSet<byte>(lineup);
            int candidate = 1;
            for (int i = 0; i < lineup.Length; i++)
            {
                if (lineup[i] != 0)
                    continue;
                while (taken.Contains((byte)candidate))
                    candidate++;
                lineup[i] = (byte)candidate++;
            }
            return lineup;
        }

        internal void Set(int seat, ulong owner, byte character)
        {
            owners[seat] = owner;
            characters[seat] = character;
        }

        internal void Clear()
        {
            for (int i = 0; i < owners.Length; i++)
                ClearSeat(i);
        }

        private void ClearSeat(int seat)
        {
            Set(seat, EmptyOwner, 0);
            tickets[seat] = Guid.Empty;
            connecting[seat] = EmptyOwner;
        }

        private int FreeSeat()
        {
            int seat = 0;
            while (seat < owners.Length && (owners[seat] != EmptyOwner || connecting[seat] != EmptyOwner))
                seat++;
            return seat;
        }
    }
}
