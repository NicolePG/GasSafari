#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using GasSafari.Audio;
using GasSafari.Core;
using GasSafari.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public class AudioMixTests
    {
        private const string Resource = "GasSafariMixer";
        private const string Bank = "Assets/_Project/Data/Sounds/SoundLibrary.asset";
        private readonly List<int> handles = new List<int>();
        private readonly List<SoundDef> transientSounds = new List<SoundDef>();
        private GameObject listener;

        [UnityTest]
        public IEnumerator LargeEventDucksMusicBySixDecibelsThenRestoresIt()
        {
            var mixer = Resources.Load<AudioMixer>(Resource);
            Assert.IsNotNull(mixer);
            foreach (string name in new[] { "Normal", "Pausa", "SlowMo" })
                Assert.IsNotNull(mixer.FindSnapshot(name), name);
            // Otras pruebas llaman a GameEvents.ClearAll(): la mezcla vuelve a suscribirse a OnSync.
            var mix = Services.Audio.GetComponent("AudioMix") as Behaviour;
            Assert.IsNotNull(mix);
            mix.enabled = false;
            mix.enabled = true;
            yield return null;
            Assert.IsTrue(mixer.GetFloat("music_duck", out float idle));
            GameEvents.RaiseSync(4, 2f);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(mixer.GetFloat("music_duck", out float ducked));
            Assert.AreEqual(idle - 6f, ducked, 0.05f);
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.IsTrue(mixer.GetFloat("music_duck", out float recovered));
            Assert.AreEqual(idle, recovered, 0.05f);
        }

        [UnityTest]
        public IEnumerator FartVoicesShareOneLimitAcrossBothPools()
        {
            EnsureListener();
            yield return null;
            var fart = AssetDatabase.LoadAssetAtPath<SoundLibrary>(Bank).Get(SoundId.FartPuff);
            var flat = Object.Instantiate(fart);
            flat.spatial = false;
            transientSounds.Add(flat);
            for (int i = 0; i < 3; i++)
                Play(fart, 0f);
            Play(flat, 0f);
            Assert.AreEqual(4, Services.Audio.ActiveFarts);
            Play(flat, 0f);
            Assert.AreEqual(4, Services.Audio.ActiveFarts);
            Assert.IsFalse(Services.Audio.IsPlaying(handles[0]));
        }

        [UnityTest]
        public IEnumerator MixedOutputStaysBelowFullScaleWithAllPoolsAndMusicLayers()
        {
            var listenerTransform = EnsureListener();
            var volumes = new[] { GameVolumes.Master, GameVolumes.Music, GameVolumes.Sfx, GameVolumes.Voices, GameVolumes.Ui };
            bool wasPaused = AudioListener.pause;
            AudioListener.pause = false;
            try
            {
                GameVolumes.Master = GameVolumes.Music = GameVolumes.Sfx = GameVolumes.Voices = GameVolumes.Ui = 1f;
                yield return null;
                var bank = AssetDatabase.LoadAssetAtPath<SoundLibrary>(Bank);
                var characters = GameCatalog.Instance.characters;
                for (int i = 0; i < 4; i++)
                {
                    Play(characters[i].sfxSet.mega, i == 0 ? 3f : 0f, listenerTransform);
                    Play(characters[i].sfxSet.voiceCheer, 0f, listenerTransform);
                }
                var effects = new[] { SoundId.AbilityRoar, SoundId.RaftHitHard, SoundId.RockImpact, SoundId.WaterSplashBig };
                for (int i = 0; i < 8; i++)
                    Play(bank.Get(effects[i % effects.Length]), 0f, listenerTransform);
                var ui = Object.Instantiate(bank.Get(SoundId.Checkpoint));
                ui.spatial = false;
                ui.name = "ui_test";
                transientSounds.Add(ui);
                for (int i = 0; i < 4; i++)
                    Play(ui, 0f);

                Services.Music.Play("mus_w3_boss", true);
                var samples = new float[1024];
                float peak = 0f;
                float end = Time.realtimeSinceStartup + 3f;
                while (Time.realtimeSinceStartup < end)
                {
                    yield return null;
                    for (int channel = 0; channel < 2; channel++)
                    {
                        AudioListener.GetOutputData(samples, channel);
                        foreach (float sample in samples)
                            peak = Mathf.Max(peak, Mathf.Abs(sample));
                    }
                }
                Assert.AreEqual(20, handles.Count);
                foreach (int handle in handles)
                    Assert.IsTrue(Services.Audio.IsPlaying(handle));
                Assert.IsTrue(Services.Music.IsPlaying && Services.Music.HasIntensityLayer && Services.Music.IntensityLevel >= 0.99f);
                Debug.Log($"M9-02 pico de mezcla {peak:F4} ({20f * Mathf.Log10(peak):F2} dBFS)");
                Assert.Greater(peak, 0.001f, "El audio de la prueba debe llegar al listener");
                Assert.Less(peak, 0.999f, "La mezcla debe dejar margen antes de saturar");
            }
            finally
            {
                Services.Music.Stop();
                AudioListener.pause = wasPaused;
                GameVolumes.Master = volumes[0];
                GameVolumes.Music = volumes[1];
                GameVolumes.Sfx = volumes[2];
                GameVolumes.Voices = volumes[3];
                GameVolumes.Ui = volumes[4];
            }
        }

        private Transform EnsureListener()
        {
            var active = Object.FindFirstObjectByType<AudioListener>();
            if (active != null)
                return active.transform;
            listener = new GameObject("AudioMix Test Listener");
            listener.AddComponent<AudioListener>();
            return listener.transform;
        }

        private void Play(SoundDef sound, float gain, Transform position = null)
        {
            Assert.IsNotNull(sound);
            int handle = Services.Audio.Play(sound, position != null ? position.position : Vector3.zero, gain, null, true);
            Assert.AreNotEqual(0, handle);
            handles.Add(handle);
        }

        [TearDown]
        public void Clear()
        {
            foreach (int handle in handles)
                Services.Audio.Stop(handle);
            handles.Clear();
            foreach (var sound in transientSounds)
                Object.Destroy(sound);
            transientSounds.Clear();
            if (listener != null)
                Object.Destroy(listener);
        }
    }
}
#endif
