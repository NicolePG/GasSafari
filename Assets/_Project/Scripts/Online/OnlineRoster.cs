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

        public OnlineRoster() => Clear();

        public ulong OwnerAt(int seat) => owners[seat];
        public byte CharacterAt(int seat) => characters[seat];

        public int SeatOf(ulong owner) => Array.IndexOf(owners, owner);

        public bool Add(ulong owner)
        {
            if (owner >= EmptyOwner || SeatOf(owner) >= 0)
                return false;
            int seat = SeatOf(EmptyOwner);
            if (seat < 0)
                return false;
            owners[seat] = owner;
            return true;
        }

        public void Remove(ulong owner)
        {
            int seat = SeatOf(owner);
            if (seat >= 0)
                Set(seat, EmptyOwner, 0);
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
                if (owners[i] != EmptyOwner && characters[i] == 0)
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
                Set(i, EmptyOwner, 0);
        }
    }
}
