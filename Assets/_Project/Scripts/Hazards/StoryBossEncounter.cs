using System;
using System.Collections.Generic;
using GasSafari.Audio;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Raft;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Hazards
{
    // Jefe de Historia de PV-86 (pulpo en W1-1..W1-3, dragón en W1-4). Aparece al tocar el checkpoint de la antepenúltima
    // marca de la barra de progreso, cierra el cauce por delante de la balsa y solo se pasa derrotándolo; a los
    // bossGiveUpTime segundos se cansa y abre el paso. El anfitrión simula y el invitado dibuja StoryBossState.
    internal abstract class StoryBossEncounter : MonoBehaviour
    {
        // Entrada invulnerable: sale, ruge y recién entonces recibe daño.
        protected const float EnterSeconds = 2.6f;
        private const float EndSeconds = 3f;
        private const float BlockerDepth = 2.5f;

        internal readonly StoryBossState State = new StoryBossState();
        protected LevelManager level;
        protected BalanceConfig balance;
        protected BossHealth health;
        protected FlowSpline flow;
        protected StoryBossView view;
        private CheckpointSystem checkpoints;
        private GameObject blocker;
        private BossPhase shownPhase;
        private ushort shownHits;
        private ushort shownTeamHits;
        private bool pending;
        private int flowHint;
        private float arenaCheckIn;
        private bool mangosShown;
        private float ramReady;
        private readonly List<GameObject> intruders = new List<GameObject>();
        private readonly List<Component> hidden = new List<Component>();

        internal event Action Appeared;
        internal event Action Defeated;
        internal event Action Retreated;
        internal event Action TeamHit;
        // Primera vez que flotan mangos de munición en esta pelea (pista corta).
        internal event Action MangosAppeared;

        // Elección del tramo (PV-86): metros que se movió el jefe respecto de la marca prevista y lo que quedó dentro.
        internal float ArenaPreferredAhead { get; private set; }
        internal float ArenaChosenAhead { get; private set; }
        internal int ArenaIntruders { get; private set; }
        internal int HiddenParts => hidden.Count;
        internal GameObject Blocker => blocker;
        internal bool HasMangosNow => AnyPickup();

        internal bool HasAppeared { get; private set; }
        internal bool IsReplica => level.IsReplica;
        internal float GiveUpTime => balance.bossGiveUpTime;
        // Índice en CheckpointSystem.Active del checkpoint de la antepenúltima marca (el primero útil es el 1).
        internal int TriggerCheckpoint => checkpoints != null ? Mathf.Max(1, checkpoints.Active.Count - 3) : 1;
        internal bool BlocksCourse => blocker != null;
        protected RaftController Raft => level.Raft;
        protected Vector3 Forward => State.Heading * Vector3.forward;
        protected Vector3 Right => State.Heading * Vector3.right;
        protected float HalfWidth => State.Width * 0.5f;
        protected abstract float EnterDuration { get; }
        // Daño por embestida (choque fuerte de la balsa contra el jefe) y espera entre embestidas.
        protected virtual float RamDamage => 0f;
        protected virtual float RamCooldown => 1.2f;

        internal static StoryBossEncounter Attach(LevelManager manager, BalanceConfig config, LevelData data)
        {
            StoryBossEncounter boss = data.StoryBoss switch
            {
                StoryBossKind.Octopus => manager.gameObject.AddComponent<OctopusEncounter>(),
                StoryBossKind.Dragon => manager.gameObject.AddComponent<DragonEncounter>(),
                _ => null
            };
            boss?.Bind(manager, config, data);
            return boss;
        }

        private void Bind(LevelManager manager, BalanceConfig config, LevelData data)
        {
            level = manager;
            balance = config;
            checkpoints = level.Checkpoints;
            flow = FindFirstObjectByType<FlowSpline>();
            health = new BossHealth(data.StoryBossHealth);
            State.Kind = data.StoryBoss;
            State.MaxHealth = State.Health = health.Max;
            view = new StoryBossView(transform);
            BuildModel();
            if (checkpoints != null && !level.IsReplica)
                checkpoints.MainCheckpointTouched += OnCheckpoint;
            GameEvents.OnRaftImpact += OnRaftImpact;
            StoryBossHooks.Active = this;
        }

        protected virtual void OnDestroy()
        {
            if (checkpoints != null)
                checkpoints.MainCheckpointTouched -= OnCheckpoint;
            GameEvents.OnRaftImpact -= OnRaftImpact;
            BossArena.Restore(hidden);
            if (StoryBossHooks.Active == this)
                StoryBossHooks.Active = null;
            view?.Dispose();
        }

        protected abstract void BuildModel();
        protected abstract void Simulate(float dt);
        protected abstract void Present(float dt);
        protected virtual void OnFightStarted() { }
        protected virtual void SimulateAlways(float dt) { }
        protected virtual void OnShotLanded(BossShot kind, Vector3 point, int owner, float payload) { }
        protected virtual Vector3 HomingTarget => State.Anchor;
        protected virtual void OnHitShown(bool team) { }

        private readonly Vector3[] shotFrom = new Vector3[StoryBossState.Shots];
        private readonly Vector3[] shotTo = new Vector3[StoryBossState.Shots];
        private readonly float[] shotAge = new float[StoryBossState.Shots];
        private readonly float[] shotDuration = new float[StoryBossState.Shots];
        private readonly float[] shotArc = new float[StoryBossState.Shots];
        private readonly float[] shotPayload = new float[StoryBossState.Shots];
        private readonly int[] shotOwner = new int[StoryBossState.Shots];
        private readonly bool[] shotHoming = new bool[StoryBossState.Shots];

        // Disparo del anfitrión: vuela 'duration' s en parábola y llama a OnShotLanded. Falso si no hay hueco.
        protected bool LaunchShot(BossShot kind, Vector3 from, Vector3 to, float duration, float arc, int owner, float payload,
            bool homing = false)
        {
            for (int i = 0; i < StoryBossState.Shots; i++)
            {
                if (State.ShotKind[i] != BossShot.None)
                    continue;
                State.ShotKind[i] = kind;
                State.ShotPosition[i] = shotFrom[i] = from;
                shotTo[i] = to;
                shotAge[i] = 0f;
                shotDuration[i] = Mathf.Max(0.05f, duration);
                shotArc[i] = arc;
                shotOwner[i] = owner;
                shotPayload[i] = payload;
                shotHoming[i] = homing;
                return true;
            }
            return false;
        }

        private void AdvanceShots(float dt)
        {
            for (int i = 0; i < StoryBossState.Shots; i++)
            {
                var kind = State.ShotKind[i];
                if (kind == BossShot.None)
                    continue;
                if (shotHoming[i])
                    shotTo[i] = HomingTarget;
                shotAge[i] += dt;
                float u = Mathf.Clamp01(shotAge[i] / shotDuration[i]);
                State.ShotPosition[i] = Vector3.Lerp(shotFrom[i], shotTo[i], u) + Vector3.up * (shotArc[i] * 4f * u * (1f - u));
                if (u < 1f)
                    continue;
                State.ShotKind[i] = BossShot.None;
                OnShotLanded(kind, shotTo[i], shotOwner[i], shotPayload[i]);
            }
        }

        protected static void Burst(Vector3 position, Color color)
        {
            if (Services.IsReady && Services.Vfx != null && Services.Vfx.Has(VFX.VfxId.FartMega))
                Services.Vfx.Play(VFX.VfxId.FartMega, position, Quaternion.identity, color);
        }
        // Pulsación de habilidad de un animal durante la pelea: verdadero si la usa el jefe (lanzar un mango).
        internal virtual bool UseAbility(PlayerAvatar avatar) => false;
        internal virtual bool BotWantsAbility(PlayerAvatar avatar) => false;

        private void OnCheckpoint(int index)
        {
            if (State.Phase == BossPhase.Waiting && !pending && index >= TriggerCheckpoint)
                pending = true;
        }

        // Pruebas y sondas: dispara el encuentro como si la balsa tocara su checkpoint.
        internal void ForceTrigger() => pending = !level.IsReplica && State.Phase == BossPhase.Waiting;

        private void FixedUpdate()
        {
            if (level.IsReplica)
                return;
            float dt = Time.fixedDeltaTime;
            if (pending && level.State == LevelState.Running && Raft != null &&
                (level.Crocodiles == null || level.Crocodiles.VisibleCount == 0))
            {
                pending = false;
                OpenArena();
            }
            if (State.Phase == BossPhase.Waiting || State.Phase == BossPhase.Gone)
                return;
            State.PhaseTime += dt;
            switch (State.Phase)
            {
                case BossPhase.Entering:
                    if (State.PhaseTime >= EnterDuration)
                    {
                        SetPhase(BossPhase.Fighting);
                        OnFightStarted();
                    }
                    break;
                case BossPhase.Fighting:
                    if (level.State != LevelState.Running)
                        break;
                    if (health.Tick(dt, balance.bossGiveUpTime))
                        SetPhase(BossPhase.Retreating);
                    else
                        Simulate(dt);
                    break;
                case BossPhase.Defeated:
                case BossPhase.Retreating:
                    if (State.PhaseTime >= EndSeconds)
                        SetPhase(BossPhase.Gone);
                    break;
            }
            SimulateAlways(dt);
            AdvanceShots(dt);
            State.Health = health.Current;
        }

        private const float MinAhead = 14f;
        private const float SearchStep = 3f;
        private const int SearchSteps = 24;

        private void OpenArena()
        {
            var start = Raft.Body.position;
            float at = flow.GetDistance(start, ref flowHint);
            float limit = NextStop(at) - 12f;
            float maxAhead = Mathf.Max(MinAhead, limit - at);
            float preferred = Mathf.Max(MinAhead, Mathf.Min(balance.bossArenaAhead, maxAhead));
            State.Width = Mathf.Clamp(flow.Width, 8f, 20f);

            // Primer tramo libre cerca de la marca prevista: se prueba la marca y luego 3 m más adelante, 3 m más atrás,
            // 6 m... (hasta ±36 m, sin pasar del siguiente checkpoint ni acercarse a menos de 14 m de la balsa).
            float chosen = preferred;
            int fewest = int.MaxValue;
            for (int k = 0; k <= SearchSteps; k++)
            {
                float offset = (k + 1) / 2 * SearchStep * (k % 2 == 1 ? 1f : -1f);
                float ahead = preferred + offset;
                if (ahead < MinAhead || ahead > maxAhead)
                    continue;
                Place(start, ahead, out var point, out var direction);
                int count = BossArena.FindIntruders(point, Quaternion.LookRotation(direction), State.Width, null);
                if (count < fewest)
                {
                    fewest = count;
                    chosen = ahead;
                }
                if (count == 0)
                    break;
            }
            Place(start, chosen, out var anchor, out var heading);
            ArenaPreferredAhead = preferred;
            ArenaChosenAhead = chosen;
            ArenaIntruders = fewest == int.MaxValue ? 0 : fewest;
            Debug.Log($"PV86ARENA {(level.Data != null ? level.Data.id : "?")} {State.Kind} marca={preferred:F0}m " +
                $"elegido={chosen:F0}m desplazado={chosen - preferred:+0;-0;0}m invasores={ArenaIntruders} ancla={anchor}");
            State.Anchor = anchor;
            State.Yaw = Quaternion.LookRotation(heading).eulerAngles.y;

            blocker = new GameObject("StoryBossBlocker", typeof(BoxCollider)) { layer = GameLayers.Boss };
            blocker.transform.SetParent(transform, false);
            blocker.transform.SetPositionAndRotation(anchor + Vector3.up * 10f + heading * (BlockerDepth * 0.5f),
                Quaternion.LookRotation(heading));
            blocker.GetComponent<BoxCollider>().size = new Vector3(State.Width + 12f, 34f, BlockerDepth);
            OnArenaOpened();
            SetPhase(BossPhase.Entering);
        }

        protected virtual void OnArenaOpened() { }

        private void Place(Vector3 start, float ahead, out Vector3 anchor, out Vector3 heading)
        {
            int hint = flowHint;
            anchor = flow.GetPointAhead(start, ref hint, ahead);
            hint = flowHint;
            heading = flow.GetDirectionAhead(start, ref hint, ahead);
            heading.y = 0f;
            heading = heading.sqrMagnitude > 0.01f ? heading.normalized : Raft.transform.forward;
            anchor.y = WaterSurface.TryGetChannelHeight(anchor, out float water) ? water : start.y;
        }

        // Embestida: un choque fuerte de la balsa contra el cierre del jefe (o muy cerca de él) le quita vida.
        private void OnRaftImpact(RaftController raft, float speed)
        {
            if (IsReplica || RamDamage <= 0f || !State.IsFighting || raft == null || raft != Raft || Time.time < ramReady ||
                Time.time < ignoreImpactsUntil)
                return;
            float strong = Services.IsReady && Services.Vfx != null && Services.Vfx.Library != null ? Services.Vfx.Library.ImpactSpeed : 6f;
            if (speed < strong || ArenaCoordinates(raft.Body.position).y > raft.Radius + 1.6f)
                return;
            ramReady = Time.time + RamCooldown;
            Damage(RamDamage, false);
            Rammed?.Invoke();
        }

        internal event Action Rammed;
        // El golpe del propio jefe a la balsa no cuenta como embestida.
        protected float ignoreImpactsUntil;

        private float NextStop(float from)
        {
            int hint = 0;
            float best = level.FinishGate != null ? flow.GetDistance(level.FinishGate.transform.position, ref hint) : flow.Length;
            if (checkpoints == null)
                return best;
            for (int i = 0; i < checkpoints.Active.Count; i++)
            {
                float d = flow.GetDistance(checkpoints.Active[i].transform.position, ref hint);
                if (d > from + 20f && d < best)
                    best = d;
            }
            return best;
        }

        protected void SetPhase(BossPhase phase)
        {
            State.Phase = phase;
            State.PhaseTime = 0f;
            if (phase == BossPhase.Defeated || phase == BossPhase.Retreating || phase == BossPhase.Gone)
            {
                State.AttackMask = State.AttackStage = 0;
                Array.Clear(State.TelegraphOn, 0, StoryBossState.Telegraphs);
                Array.Clear(State.PickupOn, 0, StoryBossState.Pickups);
                if (phase == BossPhase.Gone)
                    Array.Clear(State.ShotKind, 0, StoryBossState.Shots);
            }
            if ((phase == BossPhase.Defeated || phase == BossPhase.Retreating || phase == BossPhase.Gone) && blocker != null)
            {
                Destroy(blocker);
                blocker = null;
            }
        }

        // Daño del anfitrión. Devuelve lo aplicado.
        protected float Damage(float amount, bool team)
        {
            if (State.Phase != BossPhase.Fighting)
                return 0f;
            float applied = health.Damage(amount);
            if (applied <= 0f)
                return 0f;
            State.Hits++;
            if (team)
                State.TeamHits++;
            State.Health = health.Current;
            if (health.IsDefeated)
                SetPhase(BossPhase.Defeated);
            return applied;
        }

        // Golpe a la balsa con el sistema de siempre: frena, empuja, sacude y revienta una cámara si la dificultad lo permite
        // (nunca la última: el jefe no hunde la balsa por sí solo).
        protected void StrikeRaft(Vector3 pushVelocity, Vector3 point)
        {
            var raft = Raft;
            var body = raft.Body;
            ignoreImpactsUntil = Time.time + 0.6f;
            var flat = Vector3.ProjectOnPlane(body.velocity, Vector3.up);
            float speed = flat.magnitude;
            float loss = Mathf.Min(speed, balance.dragonHitBrake);
            if (speed > 0.01f)
                raft.ApplyThrust(-flat * (loss * body.mass / speed), body.worldCenterOfMass, ForceMode.Impulse);
            raft.ApplyThrust(pushVelocity * body.mass, body.worldCenterOfMass, ForceMode.Impulse);
            var difficulty = Services.IsReady ? Services.Session.Difficulty : null;
            var chambers = raft.GetComponent<RaftChambers>();
            if ((difficulty == null || difficulty.impactsDamageChambers) && chambers != null && chambers.IntactCount > 1)
                chambers.PopChamberAt(point);
            GameEvents.RaiseRaftImpact(raft, Mathf.Max(6.5f, pushVelocity.magnitude));
        }

        protected float WaterAt(Vector3 point)
        {
            return WaterSurface.TryGetChannelHeight(point, out float y) ? y : State.Anchor.y;
        }

        // Punto de la arena: 'back' m hacia la balsa desde el cierre y 'side' m a la derecha.
        protected Vector3 ArenaPoint(float back, float side)
        {
            var point = State.Anchor - Forward * back + Right * side;
            point.y = WaterAt(point);
            return point;
        }

        // Posición de la balsa en la arena: x lateral, y distancia hacia atrás desde el cierre.
        protected Vector2 ArenaCoordinates(Vector3 world)
        {
            var offset = world - State.Anchor;
            return new Vector2(Vector3.Dot(offset, Right), -Vector3.Dot(offset, Forward));
        }

        protected static void PlaySound(SoundId sound, Vector3 position, float gain = 0f)
        {
            if (Services.IsReady && Services.Audio != null)
                Services.Audio.Play(sound, position, gain);
        }

        private void Update()
        {
            if (State.Phase != shownPhase)
            {
                var previous = shownPhase;
                shownPhase = State.Phase;
                if (State.Phase == BossPhase.Entering || (previous == BossPhase.Waiting && State.IsVisible))
                    Notify(Appeared, true);
                else if (State.Phase == BossPhase.Defeated)
                    Defeated?.Invoke();
                else if (State.Phase == BossPhase.Retreating)
                    Retreated?.Invoke();
            }
            arenaCheckIn -= Time.deltaTime;
            if (State.IsVisible && arenaCheckIn <= 0f)
            {
                // Lo que aún invada la arena (no había tramo libre, o un peligro que se activa al acercarse la balsa) se
                // oculta mientras dure la pelea, en el anfitrión y en el invitado: ninguna pieza atraviesa al jefe.
                arenaCheckIn = 0.5f;
                int before = hidden.Count;
                if (BossArena.FindIntruders(State.Anchor, State.Heading, State.Width, intruders) > 0)
                    BossArena.Hide(intruders, hidden);
                if (hidden.Count > before)
                    Debug.Log($"PV86ARENA ocultos={intruders.Count} piezas={hidden.Count}");
            }
            if (State.Phase == BossPhase.Gone && hidden.Count > 0)
                BossArena.Restore(hidden);
            if (!mangosShown && State.IsFighting && AnyPickup())
            {
                mangosShown = true;
                MangosAppeared?.Invoke();
            }
            if (State.Hits != shownHits)
            {
                shownHits = State.Hits;
                bool team = State.TeamHits != shownTeamHits;
                shownTeamHits = State.TeamHits;
                OnHitShown(team);
                if (team)
                    TeamHit?.Invoke();
            }
            StoryBossHooks.Active = this;
            Present(Time.deltaTime);
            view.Apply(State, Time.deltaTime);
        }

        private bool AnyPickup()
        {
            for (int i = 0; i < StoryBossState.Pickups; i++)
                if (State.PickupOn[i])
                    return true;
            return false;
        }

        private void Notify(Action action, bool appeared)
        {
            if (appeared)
            {
                if (HasAppeared)
                    return;
                HasAppeared = true;
            }
            action?.Invoke();
        }

        internal static void WriteSnapshot(StoryBossEncounter boss, ref FastBufferWriter writer)
        {
            if (boss == null)
            {
                writer.WriteValueSafe((ushort)0);
                return;
            }
            int lengthAt = writer.Position;
            writer.WriteValueSafe((ushort)0);
            int start = writer.Position;
            boss.State.Write(ref writer);
            int end = writer.Position;
            writer.Seek(lengthAt);
            writer.WriteValueSafe((ushort)(end - start));
            writer.Seek(end);
        }

        // Un invitado sin jefe (otra versión de datos) salta el bloque sin desalinear el resto del estado.
        internal static void ReadSnapshot(StoryBossEncounter boss, ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out ushort length);
            if (length == 0)
                return;
            if (boss == null)
            {
                reader.Seek(reader.Position + length);
                return;
            }
            boss.State.Read(ref reader);
            boss.health.ApplyReplica(boss.State.Health, boss.State.MaxHealth);
        }
    }
}
