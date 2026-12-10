using System.Collections.Generic;
using GasSafari.Audio;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.Hazards
{
    // Pulpo gigante (PV-86): barre con un tentáculo el carril avisado y recibe mangos lanzados con la habilidad.
    // Un mango que acierta poco después del de otro animal suma octopusTeamBonus; chocarlo fuerte resta poco.
    internal sealed class OctopusEncounter : StoryBossEncounter
    {
        private const float LaneStart = 1f;
        private const float LaneLength = 16f;
        private const float SlamSeconds = 0.45f;
        private const int FloatingMangos = 5;
        private static readonly Color MangoSplash = new Color(1f, 0.72f, 0.18f);
        private static readonly Color Water = new Color(0.82f, 0.95f, 1f);

        private readonly Dictionary<int, float> nextThrow = new Dictionary<int, float>();
        private readonly Dictionary<int, int> throwsBy = new Dictionary<int, int>();
        private readonly Dictionary<int, float> nextBotThrow = new Dictionary<int, float>();
        private OctopusModel model;
        private TeamHitWindow team;
        private float attackTimer;
        private float spawnTimer;
        private BossPhase shownPhase;
        private bool roared;
        private byte shownStage;
        private byte shownAmmo;
        private float splashTimer;

        protected override float EnterDuration => EnterSeconds;
        protected override float RamDamage => balance.octopusRamDamage;
        protected override float RamCooldown => balance.octopusRamCooldown;
        internal int FloatingCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < StoryBossState.Pickups; i++)
                    if (State.PickupOn[i])
                        count++;
                return count;
            }
        }

        protected override void BuildModel()
        {
            model = OctopusModel.Create(transform, StoryBossArt.Load());
            team = new TeamHitWindow(balance.octopusTeamWindow);
        }

        protected override void OnArenaOpened()
        {
            State.Ammo = 0;
            // Decisión provisional (pendiente de playtest): 2 mangos al abrir; el resto llega cada octopusMangoEvery.
            for (int i = 0; i < 2; i++)
                SpawnMango();
            attackTimer = 3f;
            spawnTimer = balance.octopusMangoEvery;
        }

        private float LaneWidth => State.Width / 3f;
        private float LaneCenter(int lane) => (lane - 1) * LaneWidth;

        protected override void Simulate(float dt)
        {
            var raft = Raft;
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                spawnTimer = balance.octopusMangoEvery;
                if (FloatingCount < FloatingMangos)
                    SpawnMango();
            }
            var center = raft.Body.position;
            for (int i = 0; i < StoryBossState.Pickups; i++)
            {
                if (!State.PickupOn[i])
                    continue;
                var mango = State.PickupPosition[i];
                var toRaft = Vector3.ProjectOnPlane(center - mango, Vector3.up);
                float distance = toRaft.magnitude;
                if (distance < raft.Radius + 1.1f && State.Ammo < balance.octopusMangoCarry)
                {
                    State.PickupOn[i] = false;
                    State.Ammo++;
                    continue;
                }
                if (distance < 10f && distance > 0.01f)
                {
                    mango += toRaft / distance * Mathf.Min(distance, 3.4f * dt);
                    mango.y = WaterAt(mango);
                    State.PickupPosition[i] = mango;
                }
            }
            UpdateAttack(dt, raft);
        }

        private void SpawnMango()
        {
            for (int i = 0; i < StoryBossState.Pickups; i++)
            {
                if (State.PickupOn[i])
                    continue;
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    // Cerca del carril de la balsa: el mango flota a su alcance aunque el cauce sea ancho.
                    float side = Random.Range(-HalfWidth + 1.5f, HalfWidth - 1.5f);
                    if (Raft != null)
                        side = Mathf.Clamp(ArenaCoordinates(Raft.Body.position).x + Random.Range(-3.5f, 3.5f),
                            -HalfWidth + 1.5f, HalfWidth - 1.5f);
                    var point = State.Anchor - Forward * Random.Range(4f, 11f) + Right * side;
                    if (!WaterSurface.TryGetChannelHeight(point, out float y))
                        continue;
                    point.y = y;
                    State.PickupPosition[i] = point;
                    State.PickupOn[i] = true;
                    return;
                }
                return;
            }
        }

        private void UpdateAttack(float dt, RaftController raft)
        {
            bool angry = health.Normalized < 0.5f;
            switch (State.AttackStage)
            {
                case 0:
                    attackTimer -= dt;
                    if (attackTimer > 0f)
                        break;
                    var place = ArenaCoordinates(raft.Body.position);
                    int lane = Random.value < 0.7f ? Mathf.Clamp(Mathf.RoundToInt(place.x / LaneWidth) + 1, 0, 2) : Random.Range(0, 3);
                    int mask = 1 << lane;
                    if (angry && Random.value < 0.5f)
                        mask |= 1 << ((lane + Random.Range(1, 3)) % 3);
                    State.AttackMask = (byte)mask;
                    State.AttackStage = 1;
                    State.AttackProgress = 0f;
                    break;
                case 1:
                    State.AttackProgress += dt / balance.octopusSweepWarning;
                    if (State.AttackProgress >= 1f)
                    {
                        State.AttackStage = 2;
                        State.AttackProgress = 0f;
                        Slam(raft);
                    }
                    break;
                default:
                    State.AttackProgress += dt / SlamSeconds;
                    if (State.AttackProgress >= 1f)
                    {
                        State.AttackStage = 0;
                        State.AttackMask = 0;
                        attackTimer = balance.octopusSweepEvery * (angry ? 0.7f : 1f);
                    }
                    break;
            }
            for (int lane = 0; lane < 3; lane++)
            {
                bool on = State.AttackStage > 0 && (State.AttackMask & 1 << lane) != 0;
                State.TelegraphOn[lane] = on;
                if (!on)
                    continue;
                State.TelegraphCenter[lane] = ArenaPoint(LaneStart + LaneLength * 0.5f, LaneCenter(lane));
                State.TelegraphSize[lane] = new Vector3(LaneWidth - 0.3f, State.Yaw, LaneLength);
                State.TelegraphProgress[lane] = State.AttackStage == 1 ? State.AttackProgress : 1f;
            }
        }

        private void Slam(RaftController raft)
        {
            var place = ArenaCoordinates(raft.Body.position);
            for (int lane = 0; lane < 3; lane++)
            {
                if ((State.AttackMask & 1 << lane) == 0)
                    continue;
                float offset = place.x - LaneCenter(lane);
                if (Mathf.Abs(offset) > LaneWidth * 0.5f + raft.Radius * 0.4f ||
                    place.y < -raft.Radius || place.y > LaneStart + LaneLength + raft.Radius)
                    continue;
                float away = Mathf.Abs(offset) > 0.3f ? Mathf.Sign(offset) : (lane == 2 ? -1f : 1f);
                ignoreImpactsUntil = Time.time + 0.6f;
                StrikeRaft(Right * (away * balance.octopusSweepPush) - Forward * 2f, raft.Body.position);
                return;
            }
        }

        internal override bool UseAbility(PlayerAvatar avatar)
        {
            if (!State.IsFighting || State.Ammo == 0)
                return false;
            if (IsReplica)
                return true;
            int id = avatar.GetInstanceID();
            if (nextThrow.TryGetValue(id, out float ready) && Time.time < ready)
                return true;
            var target = Head + Right * Random.Range(-1.2f, 1.2f);
            var from = avatar.transform.position + Vector3.up * 1.2f;
            float distance = Vector3.Distance(from, target);
            if (!LaunchShot(BossShot.Mango, from, target, Mathf.Clamp(distance / 22f, 0.55f, 1.1f), 3.5f, id, balance.octopusMangoDamage))
                return true;
            State.Ammo--;
            nextThrow[id] = Time.time + balance.octopusThrowCooldown;
            throwsBy.TryGetValue(id, out int thrown);
            throwsBy[id] = thrown + 1;
            return true;
        }

        // Mangos lanzados por un animal en el anfitrión (pruebas online: los del invitado llegan por su comando).
        internal int ThrowsBy(PlayerAvatar avatar) =>
            avatar != null && throwsBy.TryGetValue(avatar.GetInstanceID(), out int thrown) ? thrown : 0;

        internal override bool BotWantsAbility(PlayerAvatar avatar)
        {
            if (IsReplica || !State.IsFighting || State.Ammo == 0)
                return false;
            int id = avatar.GetInstanceID();
            if (nextBotThrow.TryGetValue(id, out float ready) && Time.time < ready)
                return false;
            nextBotThrow[id] = Time.time + Random.Range(1.1f, 2.3f);
            return true;
        }

        private Vector3 Head => State.Anchor + Forward * OctopusModel.BodyBehind + Vector3.up * 2.6f;

        protected override void OnShotLanded(BossShot kind, Vector3 point, int owner, float payload)
        {
            if (kind != BossShot.Mango || !State.IsFighting)
                return;
            bool together = team.Register(owner, Time.time);
            Damage(payload + (together ? balance.octopusTeamBonus : 0f), together);
        }

        protected override void OnHitShown(bool together)
        {
            model.Flinch();
            Burst(Head + Vector3.up * 0.5f, together ? new Color(1f, 0.4f, 0.1f) : MangoSplash);
            PlaySound(together ? SoundId.CrateBreak : SoundId.RaftBounce, Head, together ? 2f : 0f);
        }

        protected override void Present(float dt)
        {
            model.Apply(State, EnterDuration, dt);
            if (State.Phase != shownPhase)
            {
                shownPhase = State.Phase;
                roared = false;
                if (shownPhase == BossPhase.Entering || shownPhase == BossPhase.Defeated)
                {
                    PlaySound(SoundId.WaterSplashBig, State.Anchor, 3f);
                    SplashRing(State.Anchor + Forward * OctopusModel.BodyBehind, 5.5f);
                }
                if (shownPhase == BossPhase.Defeated)
                    PlaySound(SoundId.BarrelExplode, Head, -2f);
            }
            if (State.Phase == BossPhase.Entering)
            {
                // Sale del agua, ruge y recién entonces se le puede dañar (la entrada es invulnerable).
                if (!roared && State.PhaseTime > EnterDuration * 0.55f)
                {
                    roared = true;
                    PlaySound(SoundId.AbilityRoar, Head, 4f);
                    model.Flinch();
                }
                splashTimer -= dt;
                if (splashTimer <= 0f)
                {
                    splashTimer = 0.3f;
                    SplashRing(State.Anchor + Forward * OctopusModel.BodyBehind, 4f);
                }
            }
            if (State.AttackStage != shownStage)
            {
                if (State.AttackStage == 1)
                    PlaySound(SoundId.CraneWarn, State.Anchor);
                else if (State.AttackStage == 2)
                {
                    PlaySound(SoundId.CraneSlam, State.Anchor, 2f);
                    for (int lane = 0; lane < 3; lane++)
                        if ((State.AttackMask & 1 << lane) != 0)
                            for (int k = 0; k < 3; k++)
                                Burst(ArenaPoint(LaneStart + 3f + k * 5f, LaneCenter(lane)), Water);
                }
                shownStage = State.AttackStage;
            }
            if (State.Ammo > shownAmmo)
                PlaySound(SoundId.PickupMango, Raft != null ? Raft.transform.position : State.Anchor);
            else if (State.Ammo < shownAmmo)
                PlaySound(SoundId.FartPuff, Raft != null ? Raft.transform.position : State.Anchor, -4f);
            shownAmmo = State.Ammo;
        }

        private void SplashRing(Vector3 center, float radius)
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f + Random.value;
                var point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                point.y = WaterAt(point) + 0.3f;
                Burst(point, Water);
            }
        }
    }
}
