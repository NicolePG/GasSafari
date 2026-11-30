using System;
using GasSafari.Raft;
using GasSafari.Team;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace GasSafari.Online
{
    [RequireComponent(typeof(NetworkRigidbody), typeof(RaftController), typeof(RaftChambers))]
    public sealed class NetworkRaft : NetworkBehaviour
    {
        private const int VelocitySamplesPerSecond = 10;
        private const float MinVelocityChange = 0.05f;
        private const byte Sinking = 1 << 4;
        private const byte Shield = 1 << 5;

        private readonly NetworkVariable<byte> chamberState = new NetworkVariable<byte>((1 << RaftChambers.CHAMBER_COUNT) - 1);
        private readonly NetworkVariable<Vector3> velocity = new NetworkVariable<Vector3>();
        private RaftController raft;
        private RaftChambers chambers;
        private NetworkTransform pose;
        private RaftCommandChannel commands;
        private Behaviour[] authorityOnly;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static bool TrialFastTiming;
#endif

        internal event Action ChambersChanged;
        public RaftController Raft => raft;
        public RaftChambers Chambers => chambers;
        public RaftCommandChannel Commands => commands;
        public Vector3 Velocity => IsServer ? raft.Body.velocity : velocity.Value;

        private void Awake()
        {
            raft = GetComponent<RaftController>();
            chambers = GetComponent<RaftChambers>();
            pose = GetComponent<NetworkTransform>();
            commands = GetComponent<RaftCommandChannel>();
            authorityOnly = new Behaviour[]
            {
                raft, GetComponent<RaftFlowReceiver>(), GetComponent<RaftStabilizer>(),
                GetComponent<RaftStateMonitor>(), GetComponent<RaftKnockoff>(), GetComponent<RaftEffects>(),
                GetComponent<TeamMeter>(), GetComponent<SyncDetector>(), GetComponent<SuperFartController>(),
                GetComponent<PingSystem>(), GetComponent<AbilitySynergySystem>(), GetComponent<RaftBuoyancy>()
            };
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                PublishChambers();
                velocity.Value = raft.Body.velocity;
                NetworkManager.NetworkTickSystem.Tick += PublishState;
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TrialFastTiming)
                NetworkManager.NetworkTimeSystem.ServerBufferSec = 0d;
#endif
            // NGO already renders buffered snapshots. Limit the additional smoothing to one tick.
            pose.SetMaxInterpolationBound(1f / NetworkManager.NetworkConfig.TickRate);
            foreach (var behaviour in authorityOnly)
            {
                if (behaviour != null)
                    behaviour.enabled = false;
            }
            raft.Body.detectCollisions = false;
            chambers.SetNetworkReplica();
            chamberState.OnValueChanged += OnChambersChanged;
            ApplyChambers(chamberState.Value);
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
                NetworkManager.NetworkTickSystem.Tick -= PublishState;
            else
                chamberState.OnValueChanged -= OnChambersChanged;
        }

        private void PublishState()
        {
            PublishChambers();
            if (NetworkManager.ServerTime.Tick % (NetworkManager.NetworkConfig.TickRate / VelocitySamplesPerSecond) != 0)
                return;

            Vector3 next = raft.Body.velocity;
            if (next.sqrMagnitude < MinVelocityChange * MinVelocityChange)
                next = Vector3.zero;
            if ((next - velocity.Value).sqrMagnitude >= MinVelocityChange * MinVelocityChange ||
                (next == Vector3.zero && velocity.Value != Vector3.zero))
                velocity.Value = next;
        }

        private void PublishChambers()
        {
            chamberState.Value = (byte)(chambers.IntactMask | (chambers.IsSinking ? Sinking : 0) |
                (chambers.HasShield ? Shield : 0));
        }

        private void OnChambersChanged(byte previous, byte current) => ApplyChambers(current);

        private void ApplyChambers(byte state)
        {
            chambers.ApplyNetworkState(state, (state & Sinking) != 0, (state & Shield) != 0);
            ChambersChanged?.Invoke();
        }

        internal void SnapToRespawn()
        {
            var body = raft.Body;
            pose.Teleport(body.position, body.rotation, transform.localScale);
        }
    }
}
