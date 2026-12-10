using System;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Raft;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Hazards
{
    internal sealed class CrocodileEncounter : MonoBehaviour
    {
        private enum State { Hidden, Surfacing, Chasing, Biting, Diving }

        private sealed class Swimmer
        {
            internal CrocodileModel Model;
            internal Vector3 Position;
            internal Quaternion Rotation;
            internal State State;
            internal float Age;
        }

        private const int MaxCount = 3;
        private const float BodyRadius = 0.52f;
        private const float SurfaceTime = 0.65f;
        private const float DiveTime = 1.1f;
        private const float BiteReach = 2.1f;
        // Propiedad, no campo estático: el inicializador corría al deserializar tras una recarga de dominio (NameToLayer prohibido ahí).
        private static int Solids => (1 << GameLayers.Environment) | (1 << GameLayers.Hazard);

        private Swimmer[] swimmers;
        private LevelManager level;
        private BalanceConfig balance;
        private CheckpointSystem checkpoints;
        private FlowSpline flow;
        private RaftController raft;
        private RaftChannelBounds banks;
        private CrocodileModel.Palette palette;
        private int flowHint;
        private float age;
        private bool triggered;

        internal event Action Appeared;
        internal bool HasAppeared { get; private set; }
        internal int VisibleCount { get; private set; }

        internal void Bind(LevelManager manager, BalanceConfig config, int count)
        {
            level = manager;
            balance = config;
            checkpoints = level.Checkpoints;
            raft = level.Raft;
            flow = FindFirstObjectByType<FlowSpline>();
            if (flow != null && level.Data.RaftBanksNarrowWidth > 0f)
                banks = new RaftChannelBounds(flow, level.Data, BodyRadius + 0.9f);
            palette = new CrocodileModel.Palette();
            swimmers = new Swimmer[Mathf.Min(count, MaxCount)];
            for (int i = 0; i < swimmers.Length; i++)
                swimmers[i] = new Swimmer { Model = CrocodileModel.Create(transform, palette, i) };
            if (checkpoints != null && !level.IsReplica)
                checkpoints.MainCheckpointTouched += OnCheckpoint;
        }

        private void OnDestroy()
        {
            if (checkpoints != null)
                checkpoints.MainCheckpointTouched -= OnCheckpoint;
            palette?.Dispose();
        }

        private void OnCheckpoint(int index)
        {
            if (triggered || index != 1 || level.State != LevelState.Running || raft == null)
                return;
            triggered = true;
            var center = raft.Body.position;
            var heading = flow != null ? flow.GetDirectionAhead(center, ref flowHint, 0f) : raft.transform.forward;
            heading.y = 0f;
            heading = heading.sqrMagnitude > 0.01f ? heading.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, heading);
            for (int i = 0; i < swimmers.Length; i++)
            {
                var swimmer = swimmers[i];
                float side = i == 0 ? -4f : i == 1 ? 4f : 0f;
                float back = i == 2 ? 7.5f : 3.8f;
                for (int j = 0; j < 6; j++)
                {
                    var position = center - heading * (back + j * 0.85f) + right * (side * (1f - j * 0.15f));
                    if (TryWaterPose(position, heading, out position) && SpawnSpaceFree(position, i))
                    {
                        swimmer.Position = position;
                        swimmer.Rotation = Quaternion.LookRotation(heading);
                        Enter(swimmer, State.Surfacing);
                        Show(swimmer, 0f, -1f, true);
                        VisibleCount++;
                        break;
                    }
                }
            }
            if (VisibleCount > 0)
                NotifyAppearance();
        }

        private bool SpawnSpaceFree(Vector3 position, int count)
        {
            for (int i = 0; i < count; i++)
                if (swimmers[i].State != State.Hidden && (swimmers[i].Position - position).sqrMagnitude < 8f)
                    return false;
            return true;
        }

        private void FixedUpdate()
        {
            if (VisibleCount == 0 || level.IsReplica)
                return;
            float dt = Time.fixedDeltaTime;
            age += dt;
            foreach (var swimmer in swimmers)
            {
                if (swimmer.State == State.Hidden)
                    continue;
                if ((age >= balance.crocodileChaseTime || level.State != LevelState.Running) &&
                    swimmer.State != State.Diving)
                    Enter(swimmer, State.Diving);
                Advance(swimmer, dt);
            }
        }

        private void Advance(Swimmer swimmer, float dt)
        {
            swimmer.Age += dt;
            var toRaft = raft.Body.position - swimmer.Position;
            toRaft.y = 0f;
            float distance = toRaft.magnitude;
            var direction = distance > 0.01f ? toRaft / distance : swimmer.Rotation * Vector3.forward;
            float reach = raft.Radius + BiteReach;
            bool canBite = distance <= reach && !raft.Buoyancy.IsAirborne && ClearToRaft(swimmer, direction, distance);

            switch (swimmer.State)
            {
                case State.Surfacing:
                    Show(swimmer, 0f, -1f + Mathf.Clamp01(swimmer.Age / SurfaceTime), false);
                    if (swimmer.Age >= SurfaceTime)
                        Enter(swimmer, State.Chasing);
                    break;
                case State.Chasing:
                    if (canBite)
                        Enter(swimmer, State.Biting);
                    else if (distance > 10f && age > 2f)
                        Enter(swimmer, State.Diving);
                    else
                        Move(swimmer, direction, dt, 0.25f, 0f);
                    break;
                case State.Biting:
                    if (!canBite)
                    {
                        Enter(swimmer, State.Chasing);
                        break;
                    }
                    float charge = Mathf.Clamp01(swimmer.Age / balance.crocodileBiteWarning);
                    Show(swimmer, Mathf.Sin(charge * Mathf.PI), 0f, false);
                    if (charge >= 1f)
                    {
                        Bite();
                        Enter(swimmer, State.Diving);
                    }
                    break;
                case State.Diving:
                    Move(swimmer, -direction, dt, 0f, -1.4f * Mathf.Clamp01(swimmer.Age / DiveTime));
                    if (swimmer.Age >= DiveTime)
                    {
                        Enter(swimmer, State.Hidden);
                        swimmer.Model.gameObject.SetActive(false);
                        VisibleCount--;
                    }
                    break;
            }
        }

        private void Bite()
        {
            var body = raft.Body;
            var flat = Vector3.ProjectOnPlane(body.velocity, Vector3.up);
            float speed = flat.magnitude;
            float loss = Mathf.Min(speed, balance.crocodileBiteBrake);
            if (speed > 0.01f)
                raft.ApplyThrust(-flat * (loss * body.mass / speed), body.worldCenterOfMass, ForceMode.Impulse);
            GameEvents.RaiseRaftImpact(raft, balance.crocodileBiteBrake);
        }

        private static void Enter(Swimmer swimmer, State state)
        {
            swimmer.State = state;
            swimmer.Age = 0f;
        }

        private void NotifyAppearance()
        {
            if (HasAppeared)
                return;
            HasAppeared = true;
            Appeared?.Invoke();
        }

        private bool ClearToRaft(Swimmer swimmer, Vector3 direction, float distance) =>
            !Physics.SphereCast(swimmer.Position + Vector3.up * BodyRadius, BodyRadius * 0.6f, direction,
                out _, Mathf.Max(0f, distance - raft.Radius), Solids, QueryTriggerInteraction.Ignore);

        private void Move(Swimmer swimmer, Vector3 direction, float dt, float open, float depth)
        {
            var turn = Quaternion.RotateTowards(swimmer.Rotation, Quaternion.LookRotation(direction), 160f * dt);
            var forward = turn * Vector3.forward;
            float step = balance.crocodileSwimSpeed * dt;
            if (!Physics.SphereCast(swimmer.Position + Vector3.up * BodyRadius, BodyRadius, forward, out _, step, Solids,
                    QueryTriggerInteraction.Ignore) && TryWaterPose(swimmer.Position + forward * step, forward, out var next))
            {
                swimmer.Position = next;
                swimmer.Rotation = turn;
            }
            else if (TryWaterPose(swimmer.Position, forward, out _))
                swimmer.Rotation = turn;
            Show(swimmer, open, depth, false);
        }

        private bool TryWaterPose(Vector3 test, Vector3 forward, out Vector3 position)
        {
            position = test;
            if (banks != null && (banks.Constrain(test) - test).sqrMagnitude > 0.0001f)
                return false;
            if (!WaterSurface.TryGetChannelHeight(test, out float y))
                return false;
            position.y = y;
            var nose = position + forward * 1.55f;
            var tail = position - forward * 1.75f;
            return WaterSurface.TryGetChannelHeight(nose, out float frontY) && Mathf.Abs(frontY - y) < 0.8f &&
                WaterSurface.TryGetChannelHeight(tail, out float backY) && Mathf.Abs(backY - y) < 0.8f &&
                !Physics.CheckCapsule(nose + Vector3.up * BodyRadius, tail + Vector3.up * BodyRadius,
                    BodyRadius, Solids, QueryTriggerInteraction.Ignore);
        }

        private static void Show(Swimmer swimmer, float open, float depth, bool snap) =>
            swimmer.Model.SetPose(swimmer.Position + Vector3.up * depth, swimmer.Rotation, open, snap);

        internal static void WriteSnapshot(CrocodileEncounter encounter, ref FastBufferWriter writer)
        {
            byte mask = 0;
            if (encounter != null)
                for (int i = 0; i < encounter.swimmers.Length; i++)
                    if (encounter.swimmers[i].State != State.Hidden)
                        mask |= (byte)(1 << i);
            writer.WriteValueSafe(mask);
            for (int i = 0; i < MaxCount; i++)
            {
                if ((mask & 1 << i) == 0)
                    continue;
                var model = encounter.swimmers[i].Model;
                writer.WriteValueSafe(model.TargetPosition);
                writer.WriteValueSafe(model.TargetRotation);
                writer.WriteValueSafe(model.TargetJaw);
            }
        }

        internal static void ReadSnapshot(CrocodileEncounter encounter, ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte mask);
            int visible = 0;
            for (int i = 0; i < MaxCount; i++)
            {
                var model = encounter != null && i < encounter.swimmers.Length ? encounter.swimmers[i].Model : null;
                if ((mask & 1 << i) == 0)
                {
                    if (model != null)
                        model.gameObject.SetActive(false);
                    continue;
                }
                reader.ReadValueSafe(out Vector3 position);
                reader.ReadValueSafe(out Quaternion rotation);
                reader.ReadValueSafe(out float jaw);
                if (model != null)
                {
                    model.SetPose(position, rotation, jaw, !model.gameObject.activeSelf);
                    visible++;
                }
            }
            if (encounter == null)
                return;
            encounter.VisibleCount = visible;
            if (visible > 0)
                encounter.NotifyAppearance();
        }
    }
}
