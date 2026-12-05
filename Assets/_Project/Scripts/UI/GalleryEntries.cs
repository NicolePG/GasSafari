using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Progression;
using UnityEngine;

namespace GasSafari.UI
{
    internal static class GalleryEntries
    {
        internal enum Tab { Hats, Rafts, Celebrations, Stories, Achievements, Music }

        internal static readonly string[] TabKeys =
        {
            "shop.tab.hats", "shop.tab.rafts", "shop.tab.celebrations", "gallery.stories", "menu.achievements", "gallery.music"
        };

        // Los hitos se usan también para desbloquear una pista de cada mundo en orden.
        // Decisión provisional, pendiente de playtest.
        private static readonly int[] MusicMilestones = { 10, 25, 40, 60, 80, 93 };

        internal sealed class Entry
        {
            public string Id, NameKey, DescriptionKey, MusicId;
            public Sprite Icon;
            public CosmeticData Cosmetic;
            public StoryVignetteData Story;
        }

        internal static IEnumerable<Entry> Read(Tab tab)
        {
            var catalog = GameCatalog.Instance;
            var progress = Services.Progression;
            if (catalog == null || progress == null)
                yield break;

            if (tab <= Tab.Celebrations)
            {
                var category = tab == Tab.Hats ? CosmeticCategory.Hat : tab == Tab.Rafts ? CosmeticCategory.Raft : CosmeticCategory.Celebration;
                foreach (var item in catalog.cosmetics)
                    if (item != null && item.category == category && Services.Cosmetics?.IsOwned(item) == true)
                        yield return new Entry { Id = item.id, NameKey = item.nameKey, Icon = item.icon, Cosmetic = item };
            }
            else if (tab == Tab.Stories)
            {
                var stories = Resources.Load<StoryLibrary>(StoryLibrary.ResourcePath);
                var watched = progress.Data.seenStoryMoments;
                if (stories?.vignettes == null || watched == null)
                    yield break;
                foreach (var story in stories.vignettes)
                {
                    if (story == null || story.prefab == null || !watched.Contains(story.id))
                        continue;
                    yield return new Entry
                    {
                        Id = story.id, NameKey = "gallery.story." + story.id.ToLowerInvariant(), Story = story,
                        Icon = story.panels != null && story.panels.Length > 0 ? story.panels[0].image : null
                    };
                }
            }
            else if (tab == Tab.Achievements)
            {
                foreach (var achievement in catalog.achievements)
                    if (achievement != null && Services.Achievements?.IsUnlocked(achievement.id) == true)
                        yield return new Entry
                        {
                            Id = achievement.id, NameKey = achievement.NameKey, DescriptionKey = achievement.DescKey, Icon = achievement.icon
                        };
            }
            else if (tab == Tab.Music)
            {
                int mangos = progress.TotalMangos;
                for (int i = 0; i < catalog.worlds.Length && i < MusicMilestones.Length; i++)
                {
                    var world = catalog.worlds[i];
                    if (world != null && mangos >= MusicMilestones[i] && Services.Music?.HasTrack(world.musicId) == true)
                        yield return new Entry { Id = world.id, NameKey = world.NameKey, MusicId = world.musicId };
                }
            }
        }
    }
}
