using System.Collections.Generic;
using GasSafari.Level;
using GasSafari.UI;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed partial class OnlineStoryRound
    {
        private readonly HashSet<ulong> introReady = new HashSet<ulong>();
        private int introToken;
        private float introDeadline;

        private void BeginHostIntro()
        {
            if (match == null || !StoryFlow.StartsWithIntro(level.Data))
                return;

            introToken = manager.ServerTime.Tick + 1;
            introDeadline = Time.realtimeSinceStartup + StoryFlow.StartDeadline;
            level.HoldCountdown(WaitingForIntro);
            level.PlayNarrative(() => introReady.Add(manager.LocalClientId), true);
        }

        private bool WaitingForIntro()
        {
            if (Time.realtimeSinceStartup >= introDeadline)
            {
                level.CloseNarrative();
                return false;
            }
            foreach (ulong id in manager.ConnectedClientsIds)
                if (!introReady.Contains(id))
                    return true;
            return false;
        }

        internal void AcceptIntroReady(ulong client, int token)
        {
            if (introToken != 0 && token == introToken && level.State == LevelState.Intro)
                introReady.Add(client);
        }

        private void ApplyIntroState(int token, LevelState state)
        {
            if (state != LevelState.Intro)
            {
                if (introToken != 0)
                    level.CloseNarrative();
                return;
            }
            if (token == 0 || introToken != 0 || match == null || !HasRaft)
                return;

            introToken = token;
            level.PlayNarrative(() =>
            {
                if (manager.IsConnectedClient && level != null && level.State == LevelState.Intro)
                    match.SendIntroReady(SceneIndex, token);
            }, true);
        }
    }
}
