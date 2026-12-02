using GasSafari.Audio;
using NUnit.Framework;
using UnityEngine;

namespace GasSafari.Tests
{
    public class SoundDefTests
    {
        [Test]
        public void EveryPlayableSoundIdHasAudioClips()
        {
            var library = UnityEditor.AssetDatabase.LoadAssetAtPath<SoundLibrary>("Assets/_Project/Data/Sounds/SoundLibrary.asset");
            Assert.IsNotNull(library);
            foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
            {
                if (id == SoundId.None)
                    continue;
                var sound = library.Get(id);
                Assert.IsNotNull(sound, id.ToString());
                Assert.IsNotEmpty(sound.clips, id.ToString());
                foreach (var clip in sound.clips)
                    Assert.IsTrue(clip != null && clip.samples > 0, id.ToString());
            }
        }

        [TestCase("stinger_victory_02", 2.8f)]
        [TestCase("stinger_fail_03", 2.6f)]
        public void SelectedStingersKeepTheirReferenceAndDuration(string id, float duration)
        {
            var library = UnityEditor.AssetDatabase.LoadAssetAtPath<MusicLibrary>("Assets/_Project/Data/Audio/MusicLibrary.asset");
            Assert.IsNotNull(library);
            var track = library.Get(id);
            Assert.IsNotNull(track);
            var clip = track.baseClip;
            Assert.IsNotNull(clip);
            Assert.AreEqual(duration, clip.length, 0.01f);
            Assert.AreEqual(2, clip.channels);
            Assert.AreEqual(44100, clip.frequency);
        }

        [Test]
        public void NextClip_NeverRepeatsTwiceInARow()
        {
            var def = ScriptableObject.CreateInstance<SoundDef>();
            def.clips = new[]
            {
                AudioClip.Create("a", 10, 1, 44100, false),
                AudioClip.Create("b", 10, 1, 44100, false),
                AudioClip.Create("c", 10, 1, 44100, false)
            };

            var last = def.NextClip();
            for (int i = 0; i < 200; i++)
            {
                var next = def.NextClip();
                Assert.AreNotSame(last, next);
                last = next;
            }
            Object.DestroyImmediate(def);
        }
    }
}
