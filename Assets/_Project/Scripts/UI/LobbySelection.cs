using System;
using System.Collections.Generic;

namespace GasSafari.UI
{
    public static class LobbySelection
    {
        public enum Seat { Empty, Choosing, Ready, Bot, Partner }
        public enum Readiness { NoHumans, Choosing, WaitingForOthers, Ready }

        public static Readiness Evaluate(IReadOnlyList<Seat> seats)
        {
            bool ready = false;
            bool choosing = false;
            foreach (var seat in seats)
            {
                ready |= seat == Seat.Ready;
                choosing |= seat == Seat.Choosing;
            }
            if (choosing)
                return ready ? Readiness.WaitingForOthers : Readiness.Choosing;
            return ready ? Readiness.Ready : Readiness.NoHumans;
        }

        public static void FillVacancies(IReadOnlyList<Seat> seats, Action<int> addBot)
        {
            for (int i = 0; i < seats.Count; i++)
            {
                if (seats[i] == Seat.Empty)
                    addBot(i);
            }
        }
    }
}
