using System;
using System.IO;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Raft;
using GasSafari.Team;
using GasSafari.VFX;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed class RaftAvatarTrial : IPlayerCommandSource, IDisposable
    {
        private const double CycleSeconds = 15d;
        private readonly bool host;
        private readonly CharacterData character;
        private readonly StreamWriter output;
        private readonly string screenshot;
        private readonly float[] audioSamples = new float[256];
        private readonly ProbeAvatar[] participants = new ProbeAvatar[2];
        private readonly int[] farts = new int[2];
        private readonly int[] abilities = new int[2];
        private NetworkCrew crew;
        private TeamMeter meter;
        private double nextSample;
        private int filledCycle = -1;
        private int supers;
        private float power;
        private double captureAt = double.PositiveInfinity;

        public PlayerCommand Current { get; private set; }

        public RaftAvatarTrial(bool host, CharacterData[] characters)
        {
            this.host = host;
            character = Array.Find(characters, item => item.id == (host ? "Alex" : "Marty"));
            string directory = Application.isEditor ? Path.GetFullPath("Builds/M8-03") : Path.GetDirectoryName(Application.dataPath);
            Directory.CreateDirectory(directory);
            string role = host ? "anfitrion" : "invitado";
            screenshot = Path.Combine(directory, $"super-pedo-{role}.png");
            output = new StreamWriter(Path.Combine(directory, $"avatares-{role}.csv")) { AutoFlush = true };
            output.WriteLine("utcTicks,serverTime,x,y,z,raftKinematic,seat0,seat1,aim0,aim1,gas0,gas1,grab0,grab1," +
                "avatarKinematic0,avatarKinematic1,collision0,collision1,farts0,farts1,abilities0,abilities1," +
                "super,power,activeFartAudio,activeFartVfx,audioPeak");
        }

        public void Attach(NetworkCrew networkCrew, TeamMeter teamMeter)
        {
            crew = networkCrew;
            meter = teamMeter;
            Current = default;
            crew.RequestSeat(character, this);
        }

        public void Step(NetworkRaft raft)
        {
            var first = crew.GetAvatar(0);
            var second = crew.GetAvatar(1);
            if (first == null || second == null)
                return;
            Cache(0, first);
            Cache(1, second);

            double now = raft.NetworkManager.ServerTime.Time;
            int cycle = (int)(now / CycleSeconds);
            double phase = now % CycleSeconds;
            float sign = host ? 1f : -1f;
            bool fart = phase >= 2d && phase < 2.1d || phase >= 4d && phase < 4.65d ||
                phase >= 7.2d && phase < 7.3d;
            bool ability = phase >= 9d && phase < 9.15d;
            Current = new PlayerCommand
            {
                SeatMove = phase >= 1d && phase < 2d ? sign * 0.3f : 0f,
                Aim = sign * Mathf.Sin((float)phase * 0.5f),
                FartPresses = unchecked((byte)(Current.FartPresses + (fart && !Current.FartHeld ? 1 : 0))),
                FartHeld = fart,
                HoldHeld = phase >= 6.3d && phase < 7.6d,
                AbilityPresses = unchecked((byte)(Current.AbilityPresses + (ability && !Current.AbilityHeld ? 1 : 0))),
                AbilityHeld = ability,
                GrabHeld = phase >= 10d && phase < 11.2d,
                SuperHeld = phase >= 12d && phase < 12.6d
            };

            if (host && phase >= 11.4d && phase < 12d && filledCycle != cycle)
            {
                meter.Set(meter.Max);
                filledCycle = cycle;
            }
            if (Time.realtimeSinceStartupAsDouble >= captureAt)
            {
                captureAt = double.PositiveInfinity;
                ScreenCapture.CaptureScreenshot(screenshot);
            }
            if (now < nextSample)
                return;
            nextSample = now + 0.1d;
            Sample(raft, now);
        }

        public void RecordCue(int slot, AvatarCue cue)
        {
            if (slot >= farts.Length)
                return;
            if (cue == AvatarCue.Ability)
                abilities[slot]++;
            else if (cue != AvatarCue.Cough)
                farts[slot]++;
        }

        public void RecordSuper(float value)
        {
            power = value;
            supers++;
            if (supers == 1)
                captureAt = Time.realtimeSinceStartupAsDouble + 0.25d;
        }

        private void Cache(int index, PlayerAvatar avatar)
        {
            if (participants[index].Avatar != avatar)
                participants[index] = new ProbeAvatar(avatar);
        }

        private void Sample(NetworkRaft raft, double now)
        {
            var a = participants[0];
            var b = participants[1];
            var position = raft.transform.position;
            string pose = FormattableString.Invariant(
                $"{DateTime.UtcNow.Ticks},{now:F3},{position.x:F3},{position.y:F3},{position.z:F3},{raft.Raft.Body.isKinematic},{a.Seat.Angle:F3},{b.Seat.Angle:F3},{a.Seat.AimOffset:F3},{b.Seat.AimOffset:F3},{a.Avatar.Gas.Normalized:F4},{b.Avatar.Gas.Normalized:F4}");
            output.WriteLine(pose + FormattableString.Invariant(
                $",{a.State.IsGrabbing},{b.State.IsGrabbing},{a.Body.isKinematic},{b.Body.isKinematic},{a.Body.detectCollisions},{b.Body.detectCollisions},{farts[0]},{farts[1]},{abilities[0]},{abilities[1]},{supers},{power:F3},{Services.Audio.ActiveFarts},{ActiveFartVfx()},{AudioPeak():F6}"));
        }

        private float AudioPeak()
        {
            AudioListener.GetOutputData(audioSamples, 0);
            float peak = 0f;
            for (int i = 0; i < audioSamples.Length; i++)
                peak = Mathf.Max(peak, Mathf.Abs(audioSamples[i]));
            return peak;
        }

        private static int ActiveFartVfx()
        {
            var pool = Services.Vfx;
            return pool.CountAll(VfxId.FartPuff) - pool.CountInactive(VfxId.FartPuff) +
                pool.CountAll(VfxId.FartBlast) - pool.CountInactive(VfxId.FartBlast) +
                pool.CountAll(VfxId.FartMega) - pool.CountInactive(VfxId.FartMega);
        }

        public void Dispose() => output.Dispose();

        private readonly struct ProbeAvatar
        {
            public readonly PlayerAvatar Avatar;
            public readonly PlayerSeat Seat;
            public readonly AvatarStateMachine State;
            public readonly Rigidbody Body;

            public ProbeAvatar(PlayerAvatar avatar)
            {
                Avatar = avatar;
                Seat = avatar.GetComponent<PlayerSeat>();
                State = avatar.GetComponent<AvatarStateMachine>();
                Body = avatar.GetComponent<Rigidbody>();
            }
        }
    }
}
