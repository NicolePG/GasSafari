using System.Collections.Generic;
using GasSafari.Audio;
using GasSafari.Bots;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.Modes
{
    // Tiro al Coco (docs/06 §1, M10-02, provisional): cada jugador en su mini balsa amarrada frente a una feria de cocos
    // sobre postes. Cada pedo dispara un coco hacia donde apunta el chorro (hacia atrás del animal); derribar un coco da
    // 1 punto y el dorado, que va y viene, goldenPoints. Gana quien tenga más puntos al acabarse el tiempo.
    public class TiroCocoGame : PartyGameBase
    {
        private const int MAX_SHOTS = 16;
        private const float SHOT_GRAVITY = 3f;
        private const float SHOT_LIFE = 2f;
        private const float SHOT_STEP = 0.25f;
        private const float SHOT_RADIUS = 0.18f;
        private const float HIT_RADIUS = 0.75f;
        private const float HIT_HEIGHT = 1f;
        private const float MUZZLE_HEIGHT = 1f;
        private const float AIM_TOLERANCE = 3f;

        [Tooltip("Puesto de cada lugar (J1..J4) en el borde sur, mirando a los cocos")]
        [SerializeField] private Transform[] spawns = new Transform[4];
        [Tooltip("Modelos MiniRaft_J1..J4")]
        [SerializeField] private GameObject[] miniModels = new GameObject[4];
        [SerializeField] private CoconutTarget[] targets = new CoconutTarget[0];
        [SerializeField] private Material shotMaterial;

        private readonly List<int> single = new List<int>(1);
        private readonly Transform[] shots = new Transform[MAX_SHOTS];
        private readonly Vector3[] shotVelocity = new Vector3[MAX_SHOTS];
        private readonly float[] shotAge = new float[MAX_SHOTS];
        private readonly int[] shotOwner = new int[MAX_SHOTS];
        private FartThruster[] thrusters = new FartThruster[0];
        private float[] nextShot = new float[0];
        private float[] targetRespawn = new float[0];
        private int[] botTarget = new int[0];
        private float[] botDelay = new float[0];

        public int ShotsFired { get; private set; }
        public int Hits { get; private set; }
        public int GoldenHits { get; private set; }
        public IReadOnlyList<CoconutTarget> Targets => targets;

        public void ConfigureArena(Transform[] raftSpawns, GameObject[] models, CoconutTarget[] coconuts, Material shot)
        {
            spawns = raftSpawns;
            miniModels = models;
            targets = coconuts;
            shotMaterial = shot;
        }

        private void OnEnable() => GameEvents.OnFart += OnFart;
        private void OnDisable() => GameEvents.OnFart -= OnFart;

        protected override void Spawn()
        {
            int n = players.Count;
            thrusters = new FartThruster[n];
            nextShot = new float[n];
            botTarget = new int[n];
            botDelay = new float[n];
            targetRespawn = new float[targets.Length];
            for (int i = 0; i < targets.Length; i++)
                targetRespawn[i] = -1f;
            for (int i = 0; i < n; i++)
            {
                int place = Mathf.Clamp(players[i].Index, 0, spawns.Length - 1);
                single.Clear();
                single.Add(i);
                var raft = SpawnRaft(spawns[place].position, spawns[place].rotation, single, data.miniRaftRadius,
                    place < miniModels.Length ? miniModels[place] : null);
                MiniRaft.Tint(raft, players[i].Color);
                // Amarrada: el resorte la devuelve a su puesto y no la deja girar.
                raft.gameObject.AddComponent<RaftSpinner>().Setup(0f, spawns[place].position);
                thrusters[i] = avatars[i] != null ? avatars[i].GetComponent<FartThruster>() : null;
                botTarget[i] = -1;
                botDelay[i] = -1f;
                // Empieza sentado del lado de los cocos (el chorro, y el disparo, salen hacia afuera del asiento).
                var seat = avatars[i] != null ? avatars[i].GetComponent<PlayerSeat>() : null;
                if (seat != null && seat.IsSeated)
                {
                    var seats = seat.Raft;
                    seat.Leave();
                    seat.Sit(seats, SeatAngleFor(raft.transform, spawns[place].forward));
                }
            }
            for (int s = 0; s < MAX_SHOTS; s++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Shot";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * (SHOT_RADIUS * 2f);
                if (shotMaterial != null)
                    go.GetComponent<MeshRenderer>().sharedMaterial = shotMaterial;
                go.SetActive(false);
                shots[s] = go.transform;
            }
        }

        // Ángulo de asiento cuyo chorro sale hacia 'outward' (el chorro apunta hacia afuera del asiento).
        private static float SeatAngleFor(Transform raft, Vector3 outward)
        {
            var local = raft.InverseTransformDirection(outward);
            return Mathf.Repeat(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, 360f);
        }

        private Vector3 ShotDirection(int player)
        {
            var thruster = thrusters[player];
            var direction = thruster != null ? -Flat(thruster.ThrustDirection) : Vector3.forward;
            return direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector3.forward;
        }

        // ---------------------------------------------------------------- disparos
        private void OnFart(PlayerAvatar avatar, FartType type, float impulse)
        {
            if (State != PartyState.Playing)
                return;
            int player = IndexOf(avatar);
            if (player < 0 || Elapsed < nextShot[player] || !avatar.GetComponent<PlayerSeat>().IsSeated)
                return;
            int slot = FreeShot();
            if (slot < 0)
                return;
            nextShot[player] = Elapsed + data.shotCooldown;
            float speed = type == FartType.Charged ? data.shotChargedSpeed : data.shotSpeed;
            var direction = ShotDirection(player);
            var launch = Quaternion.AngleAxis(-data.shotElevation, Vector3.Cross(Vector3.up, direction)) * direction;
            shotVelocity[slot] = launch * speed;
            shotAge[slot] = 0f;
            shotOwner[slot] = player;
            shots[slot].position = avatar.transform.position + Vector3.up * MUZZLE_HEIGHT + direction * 0.4f;
            shots[slot].gameObject.SetActive(true);
            ShotsFired++;
            if (Services.IsReady && Services.Audio != null)
                Services.Audio.Play(SoundId.CoconutWhistle, shots[slot].position);
        }

        private int FreeShot()
        {
            for (int s = 0; s < MAX_SHOTS; s++)
            {
                if (!shots[s].gameObject.activeSelf)
                    return s;
            }
            return -1;
        }

        protected override void Tick(float deltaTime)
        {
            for (int s = 0; s < MAX_SHOTS; s++)
            {
                if (shots[s].gameObject.activeSelf)
                    MoveShot(s, deltaTime);
            }
            for (int t = 0; t < targets.Length; t++)
            {
                if (targetRespawn[t] >= 0f && Elapsed >= targetRespawn[t])
                {
                    targetRespawn[t] = -1f;
                    targets[t].Restore();
                }
            }
        }

        // En pasos cortos para no atravesar un coco de un salto (las pruebas corren a x3).
        private void MoveShot(int s, float deltaTime)
        {
            shotAge[s] += deltaTime;
            int steps = Mathf.Max(1, Mathf.CeilToInt(shotVelocity[s].magnitude * deltaTime / SHOT_STEP));
            float dt = deltaTime / steps;
            for (int k = 0; k < steps; k++)
            {
                var from = shots[s].position;
                shotVelocity[s] += Vector3.down * (SHOT_GRAVITY * dt);
                var to = from + shotVelocity[s] * dt;
                shots[s].position = to;
                int hit = HitTarget(from, to);
                if (hit >= 0)
                {
                    Score(s, hit);
                    shots[s].gameObject.SetActive(false);
                    return;
                }
            }
            if (shots[s].position.y < 0f || shotAge[s] > SHOT_LIFE)
                shots[s].gameObject.SetActive(false);
        }

        private int HitTarget(Vector3 from, Vector3 to)
        {
            var segment = to - from;
            float lengthSq = Mathf.Max(segment.sqrMagnitude, 1e-6f);
            for (int t = 0; t < targets.Length; t++)
            {
                if (!targets[t].IsStanding)
                    continue;
                var center = targets[t].Center;
                float u = Mathf.Clamp01(Vector3.Dot(center - from, segment) / lengthSq);
                var closest = from + segment * u;
                if (Flat(closest - center).magnitude < HIT_RADIUS && Mathf.Abs(closest.y - center.y) < HIT_HEIGHT)
                    return t;
            }
            return -1;
        }

        private void Score(int s, int t)
        {
            var target = targets[t];
            target.Knock(shotVelocity[s]);
            targetRespawn[t] = Elapsed + data.targetRespawnSeconds;
            Hits++;
            int value = target.IsGolden ? data.goldenPoints : target.Points;
            if (target.IsGolden)
                GoldenHits++;
            AddScore(shotOwner[s], value);
            if (Services.IsReady && Services.Audio != null)
                Services.Audio.Play(SoundId.PickupCoconut, target.Center);
        }

        // ---------------------------------------------------------------- bots
        // Eligen el coco en pie con mejor relación puntos/distancia (al dorado le apuntan adelantándose), se acomodan en
        // el borde de la balsa, afinan con la puntería del pedo y disparan cuando el error baja de AIM_TOLERANCE.
        public override bool Drive(BotBrain bot, ref PlayerCommand command)
        {
            int me = IndexOf(bot.Avatar);
            var seat = bot.Seat;
            if (me < 0 || !seat.IsSeated)
                return false;
            command.Aim = 0f;
            command.FartHeld = false;
            command.HoldHeld = false;
            command.GrabHeld = false;
            command.Swim = Vector2.zero;
            command.SeatMove = 0f;
            if (State != PartyState.Playing)
                return true;
            int target = ChooseTarget(me);
            if (target < 0)
                return true;
            var origin = bot.Avatar.transform.position;
            var aimPoint = targets[target].Center;
            if (targets[target].IsGolden)
            {
                float flight = Flat(aimPoint - origin).magnitude / Mathf.Max(1f, data.shotSpeed);
                aimPoint += targets[target].Velocity * flight;
            }
            var wanted = Flat(aimPoint - origin);
            if (wanted.sqrMagnitude < 0.01f)
                return true;
            wanted.Normalize();

            var raft = seat.Raft;
            float dt = bot.Config.decideInterval;
            float step = balance.seatMoveSpeed * dt;
            float seatError = Mathf.DeltaAngle(seat.Angle, SeatAngleFor(raft.transform, wanted));
            if (Mathf.Abs(seatError) > balance.maxAimAngle * 0.5f)
                command.SeatMove = -Mathf.Clamp(seatError / step, -1f, 1f);
            // Puntería fina: el chorro (opuesto al disparo) hacia -wanted.
            float aim = Vector3.SignedAngle(Flat(seat.InwardDirection), -wanted, Vector3.up);
            command.Aim = Mathf.Clamp(-aim / balance.maxAimAngle, -1f, 1f);

            float error = Vector3.Angle(ShotDirection(me), wanted);
            if (error > AIM_TOLERANCE || Elapsed < nextShot[me])
            {
                botDelay[me] = -1f;
                return true;
            }
            if (botDelay[me] < 0f)
                botDelay[me] = Random.Range(0.2f, 0.5f);
            botDelay[me] -= dt;
            if (botDelay[me] <= 0f && bot.Gas.Gas >= balance.puffCost && !bot.Thruster.IsCoughing)
            {
                bot.Source.PressFart();
                botDelay[me] = -1f;
                botTarget[me] = -1;
            }
            return true;
        }

        private int ChooseTarget(int me)
        {
            int current = botTarget[me];
            if (current >= 0 && targets[current].IsStanding)
                return current;
            var origin = avatars[me] != null ? avatars[me].transform.position : transform.position;
            int best = -1;
            float bestValue = 0f;
            for (int t = 0; t < targets.Length; t++)
            {
                if (!targets[t].IsStanding || Taken(t, me))
                    continue;
                float points = targets[t].IsGolden ? data.goldenPoints : targets[t].Points;
                float value = points / (Flat(targets[t].Center - origin).magnitude + 4f) * Random.Range(0.8f, 1.2f);
                if (value > bestValue)
                {
                    bestValue = value;
                    best = t;
                }
            }
            botTarget[me] = best;
            return best;
        }

        // Otro bot ya va por ese coco (con 8 cocos sobran).
        private bool Taken(int target, int me)
        {
            for (int i = 0; i < botTarget.Length; i++)
            {
                if (i != me && botTarget[i] == target)
                    return true;
            }
            return false;
        }
    }
}
