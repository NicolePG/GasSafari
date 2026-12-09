using System;
using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using UnityEngine;

namespace GasSafari.UI
{
    public static class StoryFlow
    {
        internal const float StartDeadline = 20f;

        internal static bool StartsWithIntro(LevelData level) =>
            level != null && level.id == "W1-1" && Services.Session?.RunMode == ProgressionRules.MODE_STORY;

        internal static StoryPlayer PlayStart(Action onFinished, bool online)
        {
            var library = Resources.Load<StoryLibrary>(StoryLibrary.ResourcePath);
            var intro = library != null ? library.Get(StoryMoments.Intro) : null;
            return StoryPlayer.Play(intro, onFinished, modal: true, raceIntro: true,
                durationLimit: online ? StartDeadline - 1f : 0f);
        }

        public static void OnResults(LevelData level, Action showResults)
        {
            string bossMoment = Services.Session?.RunMode == ProgressionRules.MODE_STORY
                ? StoryMoments.AfterLevel(level != null ? level.id : null)
                : null;
            PlayUnseen(bossMoment, () => PlayUnlockedSecret(showResults));
        }

        public static void PlayUnlockedSecret(Action onFinished = null)
        {
            var progression = Services.Progression;
            var catalog = GameCatalog.Instance;
            if (progression != null && catalog != null)
            {
                foreach (var world in catalog.worlds)
                {
                    if (world != null && world.id == "W6" && progression.IsWorldUnlocked(world))
                    {
                        PlayUnseen(StoryMoments.OnWorldUnlocked(6), onFinished);
                        return;
                    }
                }
            }
            onFinished?.Invoke();
        }

        public static void PlayUnseen(string moment, Action onFinished)
        {
            var progression = Services.Progression;
            if (string.IsNullOrEmpty(moment) || progression == null)
            {
                onFinished?.Invoke();
                return;
            }

            var seen = progression.Data.seenStoryMoments ??= new List<string>();
            var library = seen.Contains(moment) ? null : Resources.Load<StoryLibrary>(StoryLibrary.ResourcePath);
            var vignette = library != null ? library.Get(moment) : null;
            if (vignette == null || vignette.prefab == null)
            {
                onFinished?.Invoke();
                return;
            }

            StoryPlayer.Play(vignette, () =>
            {
                seen.Add(moment);
                progression.Save();
                onFinished?.Invoke();
            }, modal: true);
        }
    }
}
