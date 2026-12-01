using System;
using GasSafari.Abilities;
using GasSafari.Audio;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Raft;
using GasSafari.VFX;
using UnityEngine;

namespace GasSafari.Online
{
    internal sealed class NetworkAvatar
    {
        private readonly RaftSeats raft;
        private readonly PlayerSeat seat;
        private readonly AvatarStateMachine states;
        private readonly FartCharger charger;
        private readonly AbilityRunner ability;
        private readonly CharacterAnimator animator;
        private readonly FartFeedback feedback;
        private readonly FartJuice juice;
        private readonly CharacterVoice voice;
        private readonly bool authority;

        public PlayerAvatar Avatar { get; }
        public FartThruster Thruster { get; }
        public bool IsSeated => seat.IsSeated;
        public event Action<AvatarCue, float> Cue;

        public NetworkAvatar(CharacterData character, Color color, RaftSeats raft, bool authority)
        {
            this.raft = raft;
            this.authority = authority;
            Avatar = UnityEngine.Object.Instantiate(character.prefab).GetComponent<PlayerAvatar>();
            Avatar.PlayerColor = color;
            seat = Avatar.GetComponent<PlayerSeat>();
            states = Avatar.GetComponent<AvatarStateMachine>();
            Thruster = Avatar.GetComponent<FartThruster>();
            charger = Avatar.GetComponent<FartCharger>();
            ability = Avatar.GetComponent<AbilityRunner>();
            animator = Avatar.GetComponent<CharacterAnimator>();
            feedback = Avatar.GetComponent<FartFeedback>();
            juice = Avatar.GetComponent<FartJuice>();
            voice = Avatar.GetComponent<CharacterVoice>();

            if (authority)
            {
                Thruster.Farted += OnFarted;
                Thruster.Coughed += OnCoughed;
                ability.Activated += OnAbility;
                return;
            }

            // El prefab normal conserva sus modelos y feedback. Solo el anfitrión registra peso y ejecuta lógica.
            foreach (var script in Avatar.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (script != null && !(script is CharacterAnimator || script is CharacterVoice ||
                    script is FartFeedback || script is FartJuice))
                    script.enabled = false;
            }
            foreach (var body in Avatar.GetComponentsInChildren<Rigidbody>(true))
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }
            foreach (var collider in Avatar.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            if (feedback != null)
                feedback.IsReplica = true;
        }

        public void Sit(float angle) => seat.Sit(raft, angle);

        public void Despawn()
        {
            if (Avatar == null)
                return;
            if (authority)
            {
                Thruster.Farted -= OnFarted;
                Thruster.Coughed -= OnCoughed;
                ability.Activated -= OnAbility;
                raft.RemoveCrew(seat);
            }
            Avatar.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(Avatar.gameObject);
        }

        public void Sample(ref NetworkAvatarState state)
        {
            state.Edge = NetworkAvatarState.EncodeAngle(seat.Angle);
            state.Aim = NetworkAvatarState.EncodeAxis(seat.AimOffset / raft.Controller.Balance.maxAimAngle);
            state.Movement = NetworkAvatarState.EncodeAxis(Avatar.Command.SeatMove);
            state.Hop = seat.IsSeated ? seat.HopOffset : 0f;
            state.Flags = NetworkAvatarState.PackFlags(states.State, seat.IsSeated, Thruster.IsBlasting, charger.IsCharging, state.Hop > 0f);
            state.Gas = NetworkAvatarState.EncodeFraction(Avatar.Gas.Normalized);
            state.Charge = charger.IsCharging ? NetworkAvatarState.EncodeFraction(charger.Charge01) : (byte)0;
            state.OutsidePosition = seat.IsSeated ? Vector3.zero : Avatar.transform.position;
            state.OutsideYaw = seat.IsSeated ? (ushort)0 : NetworkAvatarState.EncodeAngle(Avatar.transform.eulerAngles.y);
        }

        public void Apply(NetworkAvatarState state, float blend)
        {
            var root = Avatar.transform;
            if (seat.IsSeated != state.IsSeated)
                blend = 1f;
            if (state.IsSeated)
            {
                float angle = Mathf.LerpAngle(seat.Angle, NetworkAvatarState.DecodeAngle(state.Edge), blend);
                float aim = Mathf.Lerp(seat.AimOffset, state.Aim * (raft.Controller.Balance.maxAimAngle / sbyte.MaxValue), blend);
                seat.ApplyReplicaPose(raft, angle, aim, state.Hop);
                Thruster.ApplyReplicaState(state.IsBlasting, Quaternion.AngleAxis(aim, Vector3.up) * seat.InwardDirection);
            }
            else
            {
                seat.ApplyReplicaPose(null, 0f, 0f, 0f);
                float yaw = Mathf.LerpAngle(root.eulerAngles.y, NetworkAvatarState.DecodeAngle(state.OutsideYaw), blend);
                root.SetPositionAndRotation(Vector3.Lerp(root.position, state.OutsidePosition, blend), Quaternion.Euler(0f, yaw, 0f));
                Thruster.ApplyReplicaState(false, root.forward);
            }

            Avatar.ApplyReplicaMovement(state.Movement / (float)sbyte.MaxValue);
            states.ApplyReplicaState(state.State);
            Avatar.Gas.SetFraction(state.Gas / (float)byte.MaxValue);
            charger.ApplyReplicaCharge(state.IsCharging, state.Charge / (float)byte.MaxValue);
        }

        public void PlaySuperFart()
        {
            animator?.PlayMegaFart();
            feedback?.PlaySuperFart();
            if (authority)
                return;
            juice?.PlaySuperFart();
            voice?.Speak(VoiceKind.Effort);
        }

        public void Play(AvatarCue cue, float multiplier)
        {
            switch (cue)
            {
                case AvatarCue.Puff: Thruster.ReplayFart(FartType.Puff, multiplier); break;
                case AvatarCue.Blast: Thruster.ReplayFart(FartType.Blast, multiplier); break;
                case AvatarCue.Charged: Thruster.ReplayFart(FartType.Charged, multiplier); break;
                case AvatarCue.Cough: Thruster.ReplayCough(); break;
                case AvatarCue.Ability:
                    animator?.PlayAbility();
                    Services.Audio.Play(ability.Ability.sound, Avatar.transform.position);
                    if (ability.Ability is GallopAbility gallop)
                        gallop.PlayWake(raft.Controller);
                    break;
            }
        }

        private void OnFarted(FartType type, float impulse, float multiplier)
        {
            var cue = type == FartType.Puff ? AvatarCue.Puff : type == FartType.Blast ? AvatarCue.Blast : AvatarCue.Charged;
            Cue?.Invoke(cue, multiplier);
        }

        private void OnAbility(AbilityBase used) => Cue?.Invoke(AvatarCue.Ability, 0f);
        private void OnCoughed() => Cue?.Invoke(AvatarCue.Cough, 0f);
    }
}
