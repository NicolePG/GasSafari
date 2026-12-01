#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using GasSafari.Audio;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.UI;
using GasSafari.VFX;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace GasSafari.Online
{
    public static class OnlineVisualProbe
    {
        public const float SecondsPerLevel = 151f;
        public static readonly string[] Levels = { "W1-1", "W5-4" };

        internal static IEnumerator WatchGuest(NetSession session, string folder, float deadline)
        {
            foreach (string id in Levels)
            {
                bool Running() => LevelManager.Current?.Data.id == id && LevelManager.Current.State == LevelState.Running;
                yield return OnlineStoryProbe.WaitUntil(Running, deadline);
                if (!Running())
                    yield break;
                yield return Observe(LevelManager.Current, folder, host: false);
            }
            yield return OnlineStoryProbe.WaitUntil(() => MenuApp.Current?.Top is OnlineRoomScreen, deadline);
            yield return session.LeaveAsync();
            Application.Quit();
        }

        public static IEnumerator Observe(LevelManager level, string folder, bool host)
        {
            string id = level.Data.id;
            string path = Path.Combine(folder, id + (host ? "-host" : "-guest"));
            var raft = level.Raft.GetComponent<NetworkRaft>();
            var crew = raft.GetComponent<NetworkCrew>();
            var fountain = id == "W1-1" ? Object.FindFirstObjectByType<Trampoline>() : null;
            var gates = id == "W5-4" ? Object.FindObjectsByType<DamGate>(FindObjectsSortMode.None) : Array.Empty<DamGate>();
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            var previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            int farts = 0;
            int abilities = 0;
            int errors = 0;
            void CountCue(int seat, AvatarCue cue)
            {
                if (cue == AvatarCue.Puff)
                    farts++;
                else if (cue == AvatarCue.Ability)
                    abilities++;
            }
            void CountError(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors++;
            }
            crew.CuePlayed += CountCue;
            Application.logMessageReceived += CountError;
            float start = Time.realtimeSinceStartup;
            float nextPress = start + (host ? 2f : 4f);
            float release = float.PositiveInfinity;
            float nextFountain = start + 30f;
            bool fart = false;
            bool roar = false;
            bool gallop = false;
            bool hazardVisual = false;
            bool hazardSound = false;
            bool hazardClose = false;
            GallopWake wake = null;
            try
            {
                if (!host)
                    File.WriteAllText(Path.Combine(folder, id + ".ready"), "ready");
                while (Time.realtimeSinceStartup < start + SecondsPerLevel && level.State == LevelState.Running)
                {
                    float now = Time.realtimeSinceStartup;
                    if (now >= nextPress)
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space, Key.F));
                        release = now + 0.15f;
                        nextPress = now + 8f;
                    }
                    if (now >= release)
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        release = float.PositiveInfinity;
                    }
                    if (host && fountain != null && !hazardVisual && now >= nextFountain)
                    {
                        OnlineHazardProbe.Trigger(raft, id);
                        nextFountain = now + 30f;
                    }

                    if (!fart && Services.Audio.ActiveFarts > 0 && HasFartParticles())
                        fart = Capture(path + "-pedo.png");
                    roar |= Services.Audio.IsPlayingSound(SoundId.AbilityRoar);
                    if (wake == null && !gallop)
                        raft.TryGetComponent(out wake);
                    if (!gallop && wake != null && wake.HasTrail && Services.Audio.IsPlayingSound(SoundId.AbilityGallop))
                        gallop = Capture(path + "-galope.png");

                    if (fountain != null)
                    {
                        hazardSound |= Services.Audio.IsPlayingSound(SoundId.RaftBounce);
                        if (!hazardVisual && hazardSound && raft.Velocity.y >= 0.55f * fountain.LaunchSpeed)
                            hazardVisual = Capture(path + "-fuente.png");
                    }
                    else
                    {
                        hazardSound |= Services.Audio.IsPlayingSound(SoundId.GateOpen);
                        hazardClose |= Services.Audio.IsPlayingSound(SoundId.GateClose);
                        if (!hazardVisual && hazardSound && Array.Exists(gates, gate => gate.DoorOffset >= 0.8f * gate.DoorLift))
                            hazardVisual = Capture(path + "-compuerta.png");
                    }
                    yield return null;
                }

                float elapsed = Time.realtimeSinceStartup - start;
                File.WriteAllText(path + ".result", FormattableString.Invariant(
                    $"seconds={elapsed:F2};farts={farts};abilities={abilities};fart={fart};roar={roar};gallop={gallop};hazardVisual={hazardVisual};hazardSound={hazardSound};gateClose={hazardClose};errors={errors}"));
            }
            finally
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.settings.backgroundBehavior = previousBackground;
                Application.logMessageReceived -= CountError;
                if (crew != null)
                    crew.CuePlayed -= CountCue;
            }
        }

        private static bool HasFartParticles()
        {
            var pool = Services.Vfx;
            return pool.CountAll(VfxId.FartPuff) > pool.CountInactive(VfxId.FartPuff) ||
                pool.CountAll(VfxId.FartBlast) > pool.CountInactive(VfxId.FartBlast) ||
                pool.CountAll(VfxId.FartMega) > pool.CountInactive(VfxId.FartMega);
        }

        private static bool Capture(string path)
        {
            ScreenCapture.CaptureScreenshot(path);
            return true;
        }
    }
}
#endif
