using System;
using System.IO;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Level;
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
        private readonly StreamWriter superEvents;
        private readonly string screenshot;
        private readonly float[] audioSamples = new float[256];
        private readonly ProbeAvatar[] participants = new ProbeAvatar[2];
        private readonly int[] farts = new int[2];
        private readonly int[] abilities = new int[2];
        private readonly bool[] abilityAnimation = new bool[2];
        private readonly bool[] abilityAudio = new bool[2];
        private readonly bool[] fartAnimation = new bool[2];
        private static readonly int AbilityAnimation = Animator.StringToHash("Ability");
        private static readonly int FartPuffAnimation = Animator.StringToHash("Fart_Puff");
        private static readonly int FartBlastAnimation = Animator.StringToHash("Fart_Blast");
        private static readonly int FartMegaAnimation = Animator.StringToHash("Fart_Mega");
        private NetworkCrew crew;
        private TeamMeter meter;
        private double nextSample;
        private int filledCycle = -1;
        private int supers;
        private float power;
        private GallopWake wake;
        private bool gallopTrail;
        private double captureAt = double.PositiveInfinity;

        public PlayerCommand Current { get; private set; }

        public RaftAvatarTrial(bool host, CharacterData[] characters, string characterId, string captureDirectory)
        {
            this.host = host;
            character = Array.Find(characters, item => item.id == (characterId ?? (host ? "Alex" : "Marty")));
            string directory = captureDirectory ?? (Application.isEditor
                ? Path.GetFullPath("Builds/M8-03")
                : Path.GetDirectoryName(Application.dataPath));
            Directory.CreateDirectory(directory);
            string role = host ? "anfitrion" : "invitado";
            screenshot = Path.Combine(directory, $"super-pedo-{role}.png");
            output = new StreamWriter(Path.Combine(directory, $"avatares-{role}.csv")) { AutoFlush = true };
            superEvents = new StreamWriter(Path.Combine(directory, $"super-{role}.csv")) { AutoFlush = true };
            superEvents.WriteLine("utcTicks,power");
            output.WriteLine("utcTicks,serverTime,x,y,z,raftKinematic,seat0,seat1,aim0,aim1,gas0,gas1,grab0,grab1," +
                "avatarKinematic0,avatarKinematic1,collision0,collision1,farts0,farts1,abilities0,abilities1," +
                "super,power,activeFartAudio,activeFartVfx,audioPeak,abilityAnim0,abilityAnim1," +
                "abilityAudio0,abilityAudio1,fartAnim0,fartAnim1,gallopTrail");
        }

        public void Attach(NetworkCrew networkCrew, TeamMeter teamMeter)
        {
            crew = networkCrew;
            meter = teamMeter;
            Current = default;
            if (host && character.id == "Melman")
            {
                var anchor = new GameObject("Ancla de prueba").AddComponent<Anchor>();
                anchor.transform.position = crew.transform.position + Vector3.right * 2.5f;
            }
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
            ObserveFeedback(0);
            ObserveFeedback(1);
            if (!gallopTrail)
            {
                if (wake == null)
                    raft.TryGetComponent(out wake);
                gallopTrail = wake != null && wake.HasTrail;
            }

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
                SuperHeld = phase >= 12d && phase < 12.6d && (host || cycle % 2 == 0)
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
            superEvents.WriteLine(FormattableString.Invariant($"{DateTime.UtcNow.Ticks},{value:R}"));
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

        private void ObserveFeedback(int index)
        {
            var participant = participants[index];
            if (participant.Animator != null && participant.Animator.isInitialized)
            {
                int state = participant.Animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
                abilityAnimation[index] |= state == AbilityAnimation;
                fartAnimation[index] |= state == FartPuffAnimation || state == FartBlastAnimation || state == FartMegaAnimation;
            }
            var ability = participant.Avatar.Character.ability;
            abilityAudio[index] |= ability != null && Services.Audio.IsPlayingSound(ability.sound);
        }

        private void Sample(NetworkRaft raft, double now)
        {
            var a = participants[0];
            var b = participants[1];
            var position = raft.transform.position;
            string pose = FormattableString.Invariant(
                $"{DateTime.UtcNow.Ticks},{now:F3},{position.x:F3},{position.y:F3},{position.z:F3},{raft.Raft.Body.isKinematic},{a.Seat.Angle:F3},{b.Seat.Angle:F3},{a.Seat.AimOffset:F3},{b.Seat.AimOffset:F3},{a.Avatar.Gas.Normalized:F4},{b.Avatar.Gas.Normalized:F4}");
            string feedback = FormattableString.Invariant(
                $",{a.State.IsGrabbing},{b.State.IsGrabbing},{a.Body.isKinematic},{b.Body.isKinematic},{a.Body.detectCollisions},{b.Body.detectCollisions},{farts[0]},{farts[1]},{abilities[0]},{abilities[1]},{supers},{power:F3},{Services.Audio.ActiveFarts},{ActiveFartVfx()},{AudioPeak():F6}");
            output.WriteLine(pose + feedback +
                $",{abilityAnimation[0]},{abilityAnimation[1]},{abilityAudio[0]},{abilityAudio[1]},{fartAnimation[0]},{fartAnimation[1]},{gallopTrail}");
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

        public void Dispose()
        {
            output.Dispose();
            superEvents.Dispose();
        }

        private readonly struct ProbeAvatar
        {
            public readonly PlayerAvatar Avatar;
            public readonly PlayerSeat Seat;
            public readonly AvatarStateMachine State;
            public readonly Rigidbody Body;
            public readonly Animator Animator;

            public ProbeAvatar(PlayerAvatar avatar)
            {
                Avatar = avatar;
                Seat = avatar.GetComponent<PlayerSeat>();
                State = avatar.GetComponent<AvatarStateMachine>();
                Body = avatar.GetComponent<Rigidbody>();
                Animator = avatar.GetComponent<CharacterAnimator>()?.Animator;
            }
        }
    }
}
