using System.Collections.Generic;
using GasSafari.Audio;
using GasSafari.Bots;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.PowerUps;
using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.Modes
{
    // Balsa Chocona (docs/06 §1, M10-02, provisional): autos chocones con mini balsas en una piscina redonda. Un choque
    // que se acerca a bumpMinSpeed o más da un punto al que embiste (el que iba más rápido hacia el otro) y tira al agua
    // al animal chocado si no está agarrado. Gana quien tenga más choques al acabarse el tiempo.
    public class BalsaChoconaGame : PartyGameBase
    {
        private const float LEAD_SECONDS = 0.6f;
        private const float LOW_GAS = 0.3f;
        private const float KNOCK_LIFT = 2.5f;
        private const float CLEAR_OF_RAFTS = 2.5f;
        private const float CLEAR_OF_BEANS = 2.5f;

        [Tooltip("Salida de cada lugar (J1..J4), mirando al centro")]
        [SerializeField] private Transform[] spawns = new Transform[4];
        [Tooltip("Modelos MiniRaft_J1..J4")]
        [SerializeField] private GameObject[] miniModels = new GameObject[4];
        [SerializeField] private GameObject beansPrefab;
        [Tooltip("Radio del área donde aparecen los frijoles (m)")]
        [SerializeField] private float beanAreaRadius = 7f;
        [SerializeField] private float beanHeight = 0.6f;

        private readonly List<int> single = new List<int>(1);
        private readonly List<PowerUpBase> beans = new List<PowerUpBase>();
        private readonly List<float> beanRespawn = new List<float>();
        private RaftBumper[] bumpers = new RaftBumper[0];
        private AvatarFall[] falls = new AvatarFall[0];
        // Momento hasta el que cada pareja (a * n + b) no vuelve a puntuar.
        private float[] pairCooldown = new float[0];

        public int Bumps { get; private set; }
        public int Knockouts { get; private set; }
        public IReadOnlyList<PowerUpBase> Beans => beans;

        public void ConfigureArena(Transform[] raftSpawns, GameObject[] models, GameObject beansPickup, float areaRadius)
        {
            spawns = raftSpawns;
            miniModels = models;
            beansPrefab = beansPickup;
            beanAreaRadius = areaRadius;
        }

        protected override void Spawn()
        {
            int n = players.Count;
            bumpers = new RaftBumper[n];
            falls = new AvatarFall[n];
            pairCooldown = new float[n * n];
            for (int i = 0; i < n; i++)
            {
                int place = Mathf.Clamp(players[i].Index, 0, spawns.Length - 1);
                single.Clear();
                single.Add(i);
                var raft = SpawnRaft(spawns[place].position, spawns[place].rotation, single, data.miniRaftRadius,
                    place < miniModels.Length ? miniModels[place] : null);
                MiniRaft.Tint(raft, players[i].Color);
                bumpers[i] = raft.gameObject.AddComponent<RaftBumper>();
                bumpers[i].Bumped += OnBumped;
                falls[i] = avatars[i] != null ? avatars[i].GetComponent<AvatarFall>() : null;
            }
            if (beansPrefab == null)
                return;
            for (int i = 0; i < data.bumpBeans; i++)
            {
                beans.Add(Instantiate(beansPrefab, FreePoint(), Quaternion.identity, transform).GetComponent<PowerUpBase>());
                beanRespawn.Add(-1f);
            }
        }

        protected override void OnDestroy()
        {
            foreach (var bumper in bumpers)
            {
                if (bumper != null)
                    bumper.Bumped -= OnBumped;
            }
            base.OnDestroy();
        }

        private int RaftIndex(RaftBumper bumper)
        {
            for (int i = 0; i < bumpers.Length; i++)
            {
                if (bumpers[i] == bumper)
                    return i;
            }
            return -1;
        }

        // Llega dos veces por choque (una por balsa): el enfriamiento de la pareja descarta la segunda.
        private void OnBumped(RaftBumper self, RaftBumper other, Vector3 direction)
        {
            if (State != PartyState.Playing)
                return;
            int a = RaftIndex(self), b = RaftIndex(other);
            if (a < 0 || b < 0)
                return;
            int n = bumpers.Length;
            int pair = Mathf.Min(a, b) * n + Mathf.Max(a, b);
            if (Elapsed < pairCooldown[pair])
                return;
            // Velocidad de cada una hacia la otra antes del choque.
            float towardA = Vector3.Dot(Flat(self.LastVelocity), direction);
            float towardB = Vector3.Dot(Flat(other.LastVelocity), -direction);
            if (towardA + towardB < data.bumpMinSpeed)
                return;
            pairCooldown[pair] = Elapsed + data.bumpPairCooldown;
            int attacker = towardA >= towardB ? a : b;
            int victim = attacker == a ? b : a;
            Bumps++;
            AddScore(attacker, 1);
            var away = attacker == a ? direction : -direction;
            if (Services.IsReady && Services.Audio != null)
                Services.Audio.Play(SoundId.RaftHitHard, bumpers[victim].transform.position);
            Knock(victim, away);
        }

        // Agarrarse (docs/02 §7) salva de la caída; el punto cuenta igual.
        private void Knock(int victim, Vector3 away)
        {
            var avatar = avatars[victim];
            var fall = falls[victim];
            if (avatar == null || fall == null || fall.IsOverboard || !avatar.GetComponent<PlayerSeat>().IsSeated)
                return;
            if (avatar.GetComponent<AvatarStateMachine>().IsGrabbing)
                return;
            fall.Fall(away * data.bumpKnockSpeed + Vector3.up * KNOCK_LIFT);
            Knockouts++;
        }

        protected override void Tick(float deltaTime)
        {
            for (int i = 0; i < falls.Length; i++)
            {
                if (falls[i] != null && falls[i].IsOverboard && falls[i].TimeOverboard >= data.bumpReturnSeconds)
                {
                    falls[i].ReturnToRaft();
                    avatars[i].Gas.SetFraction(Mathf.Max(avatars[i].Gas.Normalized, 0.5f));
                }
            }
            for (int i = 0; i < beans.Count; i++)
            {
                if (!beans[i].IsCollected)
                    continue;
                if (beanRespawn[i] < 0f)
                    beanRespawn[i] = Elapsed + data.pickupRespawnSeconds;
                else if (Elapsed >= beanRespawn[i])
                {
                    beanRespawn[i] = -1f;
                    beans[i].Recycle(FreePoint());
                }
            }
        }

        // Un punto de la piscina lejos de las balsas y de los otros frijoles (si no se encuentra en 12 intentos, el último).
        private Vector3 FreePoint()
        {
            var origin = transform.position;
            Vector3 point = origin;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var flat = Random.insideUnitCircle * beanAreaRadius;
                point = origin + new Vector3(flat.x, beanHeight, flat.y);
                if (IsClear(point))
                    break;
            }
            return point;
        }

        private bool IsClear(Vector3 point)
        {
            for (int i = 0; i < rafts.Count; i++)
            {
                if (Flat(rafts[i].transform.position - point).magnitude < CLEAR_OF_RAFTS)
                    return false;
            }
            for (int i = 0; i < beans.Count; i++)
            {
                if (!beans[i].IsCollected && Flat(beans[i].transform.position - point).magnitude < CLEAR_OF_BEANS)
                    return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- bots
        // Persiguen a la balsa rival más cercana apuntando a donde estará en LEAD_SECONDS; con poco gas, van al frijol.
        public override bool TryGetHeading(BotBrain bot, Vector3 raftPosition, out Vector3 heading)
        {
            heading = Vector3.zero;
            int me = IndexOf(bot.Avatar);
            if (me < 0 || me >= rafts.Count)
                return false;
            var target = transform.position;
            bool found = false;
            if (bot.Gas.Normalized < LOW_GAS)
                found = NearestBean(raftPosition, out target);
            if (!found)
            {
                float best = float.MaxValue;
                for (int i = 0; i < rafts.Count; i++)
                {
                    if (i == me || rafts[i] == null)
                        continue;
                    var position = rafts[i].Body.position + Flat(rafts[i].Body.velocity) * LEAD_SECONDS;
                    float d = Flat(position - raftPosition).sqrMagnitude;
                    if (d < best)
                    {
                        best = d;
                        target = position;
                    }
                }
            }
            heading = Flat(target - raftPosition);
            if (heading.sqrMagnitude < 0.01f)
                heading = Flat(transform.position - raftPosition);
            if (heading.sqrMagnitude < 0.01f)
                heading = Vector3.forward;
            heading.Normalize();
            return true;
        }

        private bool NearestBean(Vector3 from, out Vector3 target)
        {
            target = from;
            float best = float.MaxValue;
            for (int i = 0; i < beans.Count; i++)
            {
                if (beans[i].IsCollected)
                    continue;
                float d = Flat(beans[i].transform.position - from).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    target = beans[i].transform.position;
                }
            }
            return best < float.MaxValue;
        }
    }
}
