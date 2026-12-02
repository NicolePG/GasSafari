using System;
using GasSafari.Core;
using GasSafari.Progression;
using UnityEngine;
using UnityEngine.Audio;

namespace GasSafari.Audio
{
    internal sealed class AudioMix : MonoBehaviour
    {
        private const float MusicTrim = -10f;
        private const float DuckDb = -6f;
        private const float Attack = 0.05f;
        private const float Release = 0.28f;
        private const float MuteDb = -80f;

        private static bool searched;
        private static AudioMixer mixer;
        private readonly float[] previousVolume = { -1f, -1f, -1f, -1f, -1f };
        private AudioMixerGroup farts;
        private AudioMixerGroup voices;
        private AudioMixerGroup ui;
        private AudioMixerGroup world;
        private AudioMixerGroup hazards;
        private AudioMixerSnapshot normal;
        private AudioMixerSnapshot pause;
        private AudioMixerSnapshot slow;
        private AudioMixerSnapshot current;
        private float duckUntil;
        private float duck;

        internal static AudioMixer Mixer
        {
            get
            {
                if (!searched)
                {
                    searched = true;
                    mixer = Resources.Load<AudioMixer>("GasSafariMixer");
                }
                return mixer;
            }
        }
        internal static AudioMixerGroup MusicOutput => Group("MusicPlayback");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMixer()
        {
            searched = false;
            mixer = null;
        }

        private static AudioMixerGroup Group(string name)
        {
            if (Mixer == null)
                return null;
            var groups = Mixer.FindMatchingGroups(name);
            return groups.Length > 0 ? groups[0] : null;
        }

        private void Awake()
        {
            if (Mixer == null)
            {
                enabled = false;
                return;
            }
            farts = Group("Farts");
            voices = Group("Voices");
            ui = Group("UI");
            world = Group("World");
            hazards = Group("Hazards");
            normal = Mixer.FindSnapshot("Normal");
            pause = Mixer.FindSnapshot("Pausa");
            slow = Mixer.FindSnapshot("SlowMo");
        }

        private void Start()
        {
            Mixer.updateMode = AudioMixerUpdateMode.UnscaledTime;
            Mixer.SetFloat("music_duck", MusicTrim);
        }

        private void OnEnable()
        {
            GameEvents.OnSync += OnSync;
            GameEvents.OnSuperFart += OnSuperFart;
            GameEvents.OnLevelFinished += OnFinish;
            GameEvents.OnRaftSunk += OnSink;
        }

        private void OnDisable()
        {
            GameEvents.OnSync -= OnSync;
            GameEvents.OnSuperFart -= OnSuperFart;
            GameEvents.OnLevelFinished -= OnFinish;
            GameEvents.OnRaftSunk -= OnSink;
        }

        internal AudioMixerGroup OutputFor(SoundDef sound)
        {
            if (sound.mixerGroup != null)
                return sound.mixerGroup;
            if (sound.isFart)
                return farts;
            string name = sound.name;
            if (name.StartsWith("voice", StringComparison.OrdinalIgnoreCase))
                return voices;
            if (name.StartsWith("ui", StringComparison.OrdinalIgnoreCase))
                return ui;
            return IsHazard(name) ? hazards : world;
        }

        private static bool IsHazard(string name) =>
            name.StartsWith("barrel", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("coconut", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("crane", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("crate", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("gate", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("geyser", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("rock", StringComparison.OrdinalIgnoreCase);

        internal void Duck(float seconds) => duckUntil = Mathf.Max(duckUntil, Time.unscaledTime + seconds);
        private void OnSuperFart(float power) => Duck(1.3f);
        private void OnFinish(float time) => Duck(1.5f);
        private void OnSink() => Duck(0.9f);
        private void OnSync(int players, float multiplier)
        {
            if (players == 4)
                Duck(0.65f);
        }

        private void LateUpdate()
        {
            SetVolume(0, "vol_master", GameVolumes.Master, -10f);
            SetVolume(1, "vol_music", GameVolumes.Music, 0f);
            SetVolume(2, "vol_sfx", GameVolumes.Sfx, -3f);
            SetVolume(3, "vol_voices", GameVolumes.Voices, -6f);
            SetVolume(4, "vol_ui", GameVolumes.Ui, -6f);

            var time = Services.TimeController;
            var snapshot = time != null && time.IsPaused ? pause : time != null && time.IsSlowMotion ? slow : normal;
            if (snapshot != null && snapshot != current)
            {
                current = snapshot;
                current.TransitionTo(0.12f);
            }

            bool active = Time.unscaledTime < duckUntil;
            float next = Mathf.MoveTowards(duck, active ? DuckDb : 0f,
                -DuckDb * Time.unscaledDeltaTime / (active ? Attack : Release));
            if (next != duck)
            {
                duck = next;
                Mixer.SetFloat("music_duck", MusicTrim + duck);
            }
        }

        private void SetVolume(int index, string name, float raw, float trim)
        {
            float volume = Mathf.Clamp01(raw);
            if (volume == previousVolume[index])
                return;
            previousVolume[index] = volume;
            float db = volume > 0f ? Mathf.Max(MuteDb, trim + 20f * Mathf.Log10(volume)) : MuteDb;
            Mixer.SetFloat(name, db);
        }
    }
}
