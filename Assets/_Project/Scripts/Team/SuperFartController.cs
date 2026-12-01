using System;
using System.Collections.Generic;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.Team
{
    // Súper Pedo Safari (docs/02 §6). Con el medidor lleno, cada animal a bordo pulsa el botón de equipo.
    [RequireComponent(typeof(RaftController), typeof(RaftSeats), typeof(TeamMeter))]
    public class SuperFartController : MonoBehaviour
    {
        [SerializeField] private BalanceConfig balance;

        private readonly List<PlayerAvatar> pressed = new List<PlayerAvatar>();
        private RaftController raft;
        private RaftSeats seats;
        private TeamMeter meter;
        private AbilitySynergySystem synergy;
        private float windowTimer;
        private bool wasReady;
        private Func<double> networkTime;
        private double networkWindowEnd;
        private double launchLead;
        private double launchAt = double.PositiveInfinity;
        private float pendingPower;

        public bool IsReady => meter.IsFull;
        public bool IsWindowOpen => pressed.Count > 0;
        public int PressedCount => pressed.Count;

        public event Action Ready;
        public event Action WindowOpened;
        public event Action<float> Launched;
        internal event Action<float, double> LaunchScheduled;

        internal void RemoveParticipant(PlayerAvatar avatar) => pressed.Remove(avatar);

        internal void SetNetworkClock(Func<double> clock, double lead = 0d)
        {
            networkTime = clock;
            launchLead = lead;
            launchAt = double.PositiveInfinity;
        }

        private void Awake()
        {
            raft = GetComponent<RaftController>();
            seats = GetComponent<RaftSeats>();
            meter = GetComponent<TeamMeter>();
            synergy = GetComponent<AbilitySynergySystem>();
        }

        private void Update()
        {
            if (!double.IsPositiveInfinity(launchAt))
                return;
            if (!meter.IsFull)
            {
                wasReady = false;
                pressed.Clear();
                return;
            }
            if (!wasReady)
            {
                wasReady = true;
                Ready?.Invoke();
            }

            double now = networkTime?.Invoke() ?? 0d;
            if (networkTime == null || pressed.Count == 0 || now <= networkWindowEnd)
                CollectPresses(now);
            if (pressed.Count == 0)
                return;

            windowTimer -= Time.deltaTime;
            int onBoard = seats.Seats.Count;
            bool timedOut = networkTime != null ? now >= networkWindowEnd : windowTimer <= 0f;
            if (pressed.Count >= onBoard || timedOut)
                Launch(onBoard > 0 ? (float)pressed.Count / onBoard : 0f, now);
        }

        private void FixedUpdate()
        {
            if (double.IsPositiveInfinity(launchAt) || networkTime() < launchAt)
                return;
            launchAt = double.PositiveInfinity;
            ApplyLaunch(pendingPower);
        }

        private void CollectPresses(double now)
        {
            var list = seats.Seats;
            for (int i = 0; i < list.Count; i++)
            {
                var avatar = list[i].Avatar;
                if (!avatar.Command.SuperHeld || pressed.Contains(avatar))
                    continue;

                if (pressed.Count == 0)
                {
                    windowTimer = balance.superFartWindow;
                    networkWindowEnd = now + balance.superFartWindow;
                    WindowOpened?.Invoke();
                }
                pressed.Add(avatar);
            }
        }

        private void Launch(float power, double now)
        {
            pressed.Clear();
            meter.Consume();
            if (synergy != null)
                power = synergy.ApplySuperFart(power);

            if (networkTime == null)
            {
                ApplyLaunch(power);
                return;
            }

            pendingPower = power;
            launchAt = now + launchLead;
            LaunchScheduled?.Invoke(power, launchAt);
        }

        private void ApplyLaunch(float power)
        {
            var forward = raft.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            var target = (forward * balance.superFartForward + Vector3.up * balance.superFartUp) * power;
            var body = raft.Body;
            raft.ApplyThrust(target - body.velocity, body.worldCenterOfMass, ForceMode.VelocityChange);

            Services.TimeController.SlowMotion(balance.superFartSlowMoScale, balance.superFartSlowMoDuration);
            GameEvents.RaiseSuperFart(power);
            Launched?.Invoke(power);
        }
    }
}
