using System.Collections.Generic;
using GasSafari.Audio;
using GasSafari.Characters;
using GasSafari.Core;
using UnityEngine;

namespace GasSafari.Hazards
{
    // Dragón (PV-86): llega volando, se acomoda sobre el agua frente a la balsa (como el pulpo) y alterna bolas de fuego y
    // picadas avisadas en el agua. Le quitan vida los pedos del equipo (un SYNC o el Súper Pedo, mucho) y las embestidas.
    internal sealed class DragonEncounter : StoryBossEncounter
    {
        // Llegada invulnerable de 3 s (decisión provisional, pendiente de playtest).
        private const float ArriveSeconds = 3f;
        private const float DiveSeconds = 1.5f;
        private const float FireRadius = 3.2f;
        private const float DiveRadius = 4f;
        // Posado sobre el agua, justo detrás del cierre: la cabeza queda sobre el cierre y, con la escala del modelo
        // (DragonModel.FightScale), se ve entero desde la cámara normal de la balsa (cenital, ~10 m de vista por delante).
        private const float HoverAhead = 2.2f;
        private const float HoverHeight = 0.9f;
        private static readonly Color Fire = new Color(1f, 0.45f, 0.08f);
        private static readonly Color Gas = new Color(0.55f, 0.95f, 0.25f);
        private static readonly Color Spray = new Color(0.85f, 0.95f, 1f);

        private readonly Dictionary<int, float> nextShot = new Dictionary<int, float>();
        private readonly BossShot[] shownShots = new BossShot[StoryBossState.Shots];
        private readonly Vector3[] lastShotPositions = new Vector3[StoryBossState.Shots];
        private DragonModel model;
        private float attackTimer;
        private bool nextIsDive;
        private Vector3 diveTarget;
        private Vector3 diveStart;
        private bool diveResolved;
        private BossPhase shownPhase;
        private byte shownStage;
        private bool roared;
        private float sprayTimer;

        protected override float EnterDuration => ArriveSeconds;
        protected override float RamDamage => balance.dragonRamDamage;
        protected override float RamCooldown => balance.octopusRamCooldown;
        protected override Vector3 HomingTarget => State.BodyPosition + Vector3.up * 0.4f;
        private Vector3 Hover => State.Anchor + Forward * HoverAhead + Vector3.up * HoverHeight;
        private Vector3 Mouth => State.BodyPosition + Quaternion.Euler(0f, State.BodyYaw, 0f) * (new Vector3(0f, 1.2f, 6.2f) * DragonModel.FightScale);

        protected override void BuildModel() => model = DragonModel.Create(transform, StoryBossArt.Load());

        private void OnEnable()
        {
            GameEvents.OnFart += OnFart;
            GameEvents.OnSync += OnSync;
            GameEvents.OnSuperFart += OnSuperFart;
        }

        private void OnDisable()
        {
            GameEvents.OnFart -= OnFart;
            GameEvents.OnSync -= OnSync;
            GameEvents.OnSuperFart -= OnSuperFart;
        }

        protected override void OnArenaOpened()
        {
            State.BodyPosition = State.Anchor + Forward * 75f + Vector3.up * 46f;
            State.BodyYaw = Quaternion.LookRotation(-Forward).eulerAngles.y;
            attackTimer = 2.5f;
        }

        // Vuelo fuera de la pelea (llegada, caída y retirada); Simulate lleva el de la pelea.
        protected override void SimulateAlways(float dt)
        {
            switch (State.Phase)
            {
                case BossPhase.Entering:
                {
                    float u = Mathf.SmoothStep(0f, 1f, State.PhaseTime / ArriveSeconds);
                    var start = State.Anchor + Forward * 75f + Vector3.up * 46f;
                    var bend = State.Anchor + Forward * 22f + Vector3.up * 9f;
                    State.BodyPosition = Vector3.Lerp(Vector3.Lerp(start, bend, u), Vector3.Lerp(bend, Hover, u), u);
                    if (State.PhaseTime > ArriveSeconds - 1.2f && Raft != null)
                    {
                        // Viento de las alas al posarse: empuja la balsa hacia atrás con suavidad.
                        var body = Raft.Body;
                        Raft.ApplyThrust(-Forward * (body.mass * 3.5f * dt), body.worldCenterOfMass, ForceMode.Impulse);
                    }
                    break;
                }
                case BossPhase.Defeated:
                {
                    var fall = State.BodyPosition + (Vector3.down * (6f + State.PhaseTime * 9f) + Forward * 3f) * dt;
                    fall.y = Mathf.Max(fall.y, State.Anchor.y - 5f);
                    State.BodyPosition = fall;
                    break;
                }
                case BossPhase.Retreating:
                    State.BodyPosition += (Forward * 24f + Vector3.up * 16f) * dt;
                    State.BodyYaw = Mathf.MoveTowardsAngle(State.BodyYaw, Quaternion.LookRotation(Forward).eulerAngles.y, 120f * dt);
                    break;
            }
        }

        protected override void Simulate(float dt)
        {
            var raft = Raft;
            var raftPosition = raft.Body.position;
            bool angry = health.Normalized < 0.5f;
            if (State.AttackMask != 2 || State.AttackStage != 2)
            {
                float t = health.Elapsed;
                var hover = Hover + Right * (Mathf.Sin(t * 0.45f) * HalfWidth * 0.2f) + Vector3.up * (Mathf.Sin(t * 1.3f) * 0.25f +
                    (State.AttackMask == 2 ? 3f * State.AttackProgress : 0f));
                State.BodyPosition = Vector3.MoveTowards(State.BodyPosition, hover, 14f * dt);
                var look = raftPosition - State.BodyPosition;
                look.y = 0f;
                if (look.sqrMagnitude > 0.1f)
                    State.BodyYaw = Mathf.MoveTowardsAngle(State.BodyYaw, Quaternion.LookRotation(look).eulerAngles.y, 90f * dt);
            }
            switch (State.AttackStage)
            {
                case 0:
                    attackTimer -= dt;
                    if (attackTimer <= 0f)
                        StartAttack(raft.Body.position + Vector3.ProjectOnPlane(raft.Body.velocity, Vector3.up) * 0.4f);
                    break;
                case 1:
                    State.AttackProgress += dt / (State.AttackMask == 1 ? balance.dragonFireWarning : balance.dragonDiveWarning);
                    State.TelegraphProgress[0] = Mathf.Clamp01(State.AttackProgress);
                    if (State.AttackProgress < 1f)
                        break;
                    if (State.AttackMask == 1)
                        EndAttack(angry);
                    else
                    {
                        State.AttackStage = 2;
                        State.AttackProgress = 0f;
                        diveStart = State.BodyPosition;
                        diveResolved = false;
                    }
                    break;
                default:
                    State.AttackProgress += dt / DiveSeconds;
                    float u = Mathf.Clamp01(State.AttackProgress);
                    var low = diveTarget + Vector3.up * 2.2f;
                    State.BodyPosition = Vector3.Lerp(Vector3.Lerp(diveStart, low, u), Vector3.Lerp(low, Hover, u), u);
                    var path = low - diveStart;
                    path.y = 0f;
                    if (path.sqrMagnitude > 0.1f && u < 0.5f)
                        State.BodyYaw = Quaternion.LookRotation(path).eulerAngles.y;
                    if (!diveResolved && u >= 0.5f)
                    {
                        diveResolved = true;
                        State.TelegraphOn[0] = false;
                        var offset = Vector3.ProjectOnPlane(raft.Body.position - diveTarget, Vector3.up);
                        if (offset.magnitude < DiveRadius + raft.Radius * 0.5f && !raft.Buoyancy.IsAirborne)
                            StrikeRaft((path.sqrMagnitude > 0.1f ? path.normalized : -Forward) * balance.dragonHitPush * 1.2f +
                                Vector3.up * 1.5f, raft.Body.position);
                    }
                    if (u >= 1f)
                        EndAttack(angry);
                    break;
            }
        }

        private void StartAttack(Vector3 target)
        {
            var place = ArenaCoordinates(target);
            target = ArenaPoint(Mathf.Clamp(place.y, 2.5f, 18f), Mathf.Clamp(place.x, -HalfWidth + 1.5f, HalfWidth - 1.5f));
            bool dive = nextIsDive;
            nextIsDive = Random.value < 0.4f;
            State.AttackMask = (byte)(dive ? 2 : 1);
            State.AttackStage = 1;
            State.AttackProgress = 0f;
            State.TelegraphOn[0] = true;
            State.TelegraphCenter[0] = target;
            float diameter = (dive ? DiveRadius : FireRadius) * 2f;
            State.TelegraphSize[0] = new Vector3(diameter, 0f, diameter);
            State.TelegraphProgress[0] = 0f;
            diveTarget = target;
            if (!dive)
                LaunchShot(BossShot.Fireball, Mouth, target, balance.dragonFireWarning, 3f, 0, 0f);
        }

        private void EndAttack(bool angry)
        {
            State.AttackStage = 0;
            State.AttackMask = 0;
            State.TelegraphOn[0] = false;
            attackTimer = balance.dragonAttackEvery * (angry ? 0.7f : 1f) * Random.Range(0.85f, 1.15f);
        }

        protected override void OnShotLanded(BossShot kind, Vector3 point, int owner, float payload)
        {
            if (kind == BossShot.Fireball)
            {
                var raft = Raft;
                var offset = Vector3.ProjectOnPlane(raft.Body.position - point, Vector3.up);
                if (State.IsFighting && offset.magnitude < FireRadius + raft.Radius * 0.5f && !raft.Buoyancy.IsAirborne)
                    StrikeRaft((offset.sqrMagnitude > 0.01f ? offset.normalized : -Forward) * balance.dragonHitPush, point);
                return;
            }
            Damage(payload, kind == BossShot.BigFart);
        }

        private bool CanBeShot(Vector3 from) =>
            !IsReplica && State.IsFighting && Raft != null &&
            (State.BodyPosition - Raft.Body.position).sqrMagnitude < balance.dragonFartRange * balance.dragonFartRange &&
            (from - Raft.Body.position).sqrMagnitude < (Raft.Radius + 2.5f) * (Raft.Radius + 2.5f);

        private void OnFart(PlayerAvatar avatar, FartType type, float impulse)
        {
            if (avatar == null || !CanBeShot(avatar.transform.position))
                return;
            int id = avatar.GetInstanceID();
            if (nextShot.TryGetValue(id, out float ready) && Time.time < ready)
                return;
            nextShot[id] = Time.time + 0.3f;
            float damage = type == FartType.Charged ? balance.dragonChargedDamage
                : type == FartType.Blast ? balance.dragonBlastDamage : balance.dragonPuffDamage;
            Shoot(BossShot.Fart, avatar.transform.position + Vector3.up * 1.2f, damage);
        }

        private void OnSync(int players, float multiplier)
        {
            if (players >= 2 && Raft != null && CanBeShot(Raft.Body.position))
                Shoot(BossShot.BigFart, Raft.Body.position + Vector3.up * 1.5f, balance.dragonSyncDamage * players);
        }

        private void OnSuperFart(float power)
        {
            if (Raft != null && CanBeShot(Raft.Body.position))
                Shoot(BossShot.BigFart, Raft.Body.position + Vector3.up * 1.5f, balance.dragonSuperFartDamage);
        }

        private void Shoot(BossShot kind, Vector3 from, float damage)
        {
            float duration = Mathf.Clamp(Vector3.Distance(from, HomingTarget) / 32f, 0.3f, 0.9f);
            if (!LaunchShot(kind, from, HomingTarget, duration, 1.5f, 0, damage, true))
                Damage(damage, kind == BossShot.BigFart);
        }

        protected override void OnHitShown(bool team)
        {
            model.Flinch();
            Burst(State.BodyPosition + Vector3.up, team ? new Color(1f, 0.9f, 0.2f) : Gas);
            PlaySound(team ? SoundId.FartMega : SoundId.RaftBounce, State.BodyPosition, team ? 0f : -3f);
        }

        protected override void Present(float dt)
        {
            model.Apply(State, State.Anchor.y, dt);
            if (State.Phase != shownPhase)
            {
                shownPhase = State.Phase;
                roared = false;
                if (shownPhase == BossPhase.Entering)
                    PlaySound(SoundId.CoconutWhistle, State.Anchor, 4f);
                else if (shownPhase == BossPhase.Defeated || shownPhase == BossPhase.Retreating)
                    PlaySound(SoundId.AbilityRoar, State.BodyPosition, 4f);
            }
            if (State.Phase == BossPhase.Entering && !roared && State.PhaseTime > ArriveSeconds - 1f)
            {
                roared = true;
                PlaySound(SoundId.AbilityRoar, State.BodyPosition, 6f);
                PlaySound(SoundId.GeyserBurst, State.Anchor, 2f);
            }
            if (State.Phase == BossPhase.Defeated && !roared && State.BodyPosition.y < State.Anchor.y + 1f)
            {
                roared = true;
                PlaySound(SoundId.WaterSplashBig, State.BodyPosition, 4f);
                for (int i = 0; i < 6; i++)
                    Burst(State.BodyPosition + new Vector3(Mathf.Cos(i) * 4f, 1f, Mathf.Sin(i) * 4f), Spray);
            }
            sprayTimer -= dt;
            if (State.IsVisible && State.Phase != BossPhase.Defeated && State.BodyPosition.y < State.Anchor.y + 12f && sprayTimer <= 0f)
            {
                sprayTimer = 0.35f;
                var below = new Vector3(State.BodyPosition.x, State.Anchor.y + 0.3f, State.BodyPosition.z);
                Burst(below + Random.insideUnitSphere * 2.5f, Spray);
            }
            if (State.AttackStage != shownStage)
            {
                if (State.AttackStage == 1)
                    PlaySound(State.AttackMask == 1 ? SoundId.GeyserWarn : SoundId.RockWarn, State.TelegraphCenter[0], 2f);
                else if (State.AttackStage == 2)
                    PlaySound(SoundId.CoconutWhistle, State.BodyPosition, 2f);
                shownStage = State.AttackStage;
            }
            for (int i = 0; i < StoryBossState.Shots; i++)
            {
                var kind = State.ShotKind[i];
                if (kind == BossShot.None && shownShots[i] == BossShot.Fireball)
                {
                    PlaySound(SoundId.BarrelExplode, lastShotPositions[i], 2f);
                    Burst(lastShotPositions[i], Fire);
                    Burst(lastShotPositions[i] + Vector3.up, new Color(1f, 0.75f, 0.2f));
                }
                else if (kind == BossShot.Fireball && shownShots[i] != BossShot.Fireball)
                    PlaySound(SoundId.FartBlast, Mouth, -2f);
                shownShots[i] = kind;
                lastShotPositions[i] = State.ShotPosition[i];
            }
        }
    }
}
