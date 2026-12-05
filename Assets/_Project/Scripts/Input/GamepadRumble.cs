using System.Collections.Generic;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Team;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GasSafari.Input
{
    public sealed class GamepadRumble : MonoBehaviour
    {
        // Decisión provisional, pendiente de playtest. Velocidad normal al contacto, en m/s.
        internal const float ImpactThreshold = 2f;

        private readonly List<(PlayerSlot slot, PlayerSeat seat)> players = new List<(PlayerSlot, PlayerSeat)>();
        private readonly List<(RaftController raft, SuperFartController controller, System.Action<float> handler)> rafts =
            new List<(RaftController, SuperFartController, System.Action<float>)>();
        private readonly List<Pulse> active = new List<Pulse>();
        private float lastScale;

        private struct Pulse
        {
            public Gamepad Pad;
            public float Low, High, Until;
        }

        internal void Track(PlayerSlot slot, PlayerSeat seat)
        {
            if (!slot.IsBot && !slot.IsRemote)
                players.Add((slot, seat));
        }

        internal void Watch(RaftController raft)
        {
            if (!raft.TryGetComponent<SuperFartController>(out var controller))
                return;
            System.Action<float> handler = _ => ForCrew(raft, SuperFart);
            rafts.Add((raft, controller, handler));
            if (isActiveAndEnabled)
                controller.Launched += handler;
        }

        private void OnEnable()
        {
            GameEvents.OnRaftImpact += OnImpact;
            GameEvents.OnFart += OnFart;
            foreach (var body in rafts)
                if (body.controller != null)
                    body.controller.Launched += body.handler;
        }

        private void OnDisable()
        {
            GameEvents.OnRaftImpact -= OnImpact;
            GameEvents.OnFart -= OnFart;
            foreach (var body in rafts)
                if (body.controller != null)
                    body.controller.Launched -= body.handler;
            StopAll();
        }

        private void OnFart(PlayerAvatar avatar, FartType type, float _)
        {
            if (type != FartType.Blast)
                return;
            foreach (var player in players)
                if (player.seat != null && player.seat.Avatar == avatar)
                    Burst(player.slot);
        }

        private void OnImpact(RaftController raft, float speed)
        {
            if (speed < ImpactThreshold)
                return;
            foreach (var player in players)
                if (player.seat != null && player.seat.Raft != null && player.seat.Raft.Controller == raft)
                    Impact(player.slot, speed);
        }

        private void ForCrew(RaftController raft, System.Action<PlayerSlot> effect)
        {
            foreach (var player in players)
                if (player.seat != null && player.seat.Raft != null && player.seat.Raft.Controller == raft)
                    effect(player.slot);
        }

        public void Burst(PlayerSlot slot) => Play(slot, 0.18f, 0.38f, 0.16f);
        public void SuperFart(PlayerSlot slot) => Play(slot, 0.9f, 0.55f, 0.42f);

        public void Impact(PlayerSlot slot, float speed)
        {
            if (speed < ImpactThreshold)
                return;
            float weight = Mathf.InverseLerp(ImpactThreshold, 12f, speed);
            Play(slot, Mathf.Lerp(0.22f, 0.7f, weight), Mathf.Lerp(0.08f, 0.5f, weight), Mathf.Lerp(0.12f, 0.28f, weight));
        }

        private void Play(PlayerSlot slot, float low, float high, float seconds)
        {
            float scale = CurrentScale;
            if (slot == null || scale <= 0f || !isActiveAndEnabled)
                return;

            var input = slot.Input;
            if (input == null && Services.Session != null)
            {
                foreach (var player in Services.Session.Players)
                    if (player.Partner == slot)
                        input = player.Input;
            }
            if (input == null)
                return;
            foreach (var device in input.devices)
                if (device is Gamepad pad && pad.added)
                    PlayPad(pad, low, high, seconds, scale);
        }

        private void PlayPad(Gamepad pad, float low, float high, float seconds, float scale)
        {
            float now = Time.unscaledTime;
            var pulse = new Pulse { Pad = pad, Low = low, High = high, Until = now + seconds };
            int index = -1;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].Pad != pad)
                    continue;
                index = i;
                var previous = active[i];
                if (previous.Until > now && Mathf.Max(previous.Low, previous.High) > Mathf.Max(low, high))
                    return;
                break;
            }
            if (index < 0)
                active.Add(pulse);
            else
                active[index] = pulse;
            pad.SetMotorSpeeds(low * scale, high * scale);
        }

        private static float CurrentScale => GameSettings.Vibration && Time.timeScale > 0f ? GameSettings.VibrationIntensity : 0f;

        private void Update()
        {
            float scale = CurrentScale;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var pulse = active[i];
                if (!pulse.Pad.added || scale <= 0f || Time.unscaledTime >= pulse.Until)
                {
                    Stop(pulse.Pad);
                    active.RemoveAt(i);
                }
                else if (!Mathf.Approximately(scale, lastScale))
                    pulse.Pad.SetMotorSpeeds(pulse.Low * scale, pulse.High * scale);
            }
            lastScale = scale;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                StopAll();
        }

        private void StopAll()
        {
            foreach (var pulse in active)
                Stop(pulse.Pad);
            active.Clear();
        }

        private static void Stop(Gamepad pad)
        {
            if (pad.added)
                pad.SetMotorSpeeds(0f, 0f);
        }
    }
}
