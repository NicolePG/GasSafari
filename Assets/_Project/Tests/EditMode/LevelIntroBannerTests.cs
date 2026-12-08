using GasSafari.Level;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;

namespace GasSafari.Tests
{
    // PV-83: el cartel de inicio sale en los niveles con nombre y mecánica, no en el tutorial.
    public class LevelIntroBannerTests
    {
        [Test]
        public void ShowsForStoryLevelsButNotTheTutorial()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            try
            {
                Assert.IsFalse(LevelIntroBanner.ShowsFor(null));
                level.id = "W1-1";
                Assert.IsTrue(LevelIntroBanner.ShowsFor(level));
                level.id = "W5-5";
                Assert.IsTrue(LevelIntroBanner.ShowsFor(level));
                level.id = "T-0";
                Assert.IsFalse(LevelIntroBanner.ShowsFor(level), "el tutorial ya tiene su tarjeta arriba");
                level.id = "X-9";
                Assert.IsFalse(LevelIntroBanner.ShowsFor(level), "sin textos no hay cartel");
            }
            finally
            {
                Object.DestroyImmediate(level);
            }
        }
    }
}
