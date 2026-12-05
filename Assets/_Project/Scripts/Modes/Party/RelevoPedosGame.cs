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
    // Relevo de Pedos (docs/06 §1, M10-02, provisional): dos equipos (los de Balsa-Gol) en su balsa, cada uno por su carril
    // de un canal recto. Ida y vuelta dos veces; en cada tramo solo un animal de la balsa está de turno (los demás descansan
    // sin poder moverse ni tirarse pedos) y al llegar a la zona de relevo del extremo el turno pasa al compañero.
    public class RelevoPedosGame : PartyGameBase
    {
        private const float OVERBOARD_RETURN = 4f;
        private const float RING_ABOVE_HEAD = 0.45f;

        [Tooltip("Salida de cada equipo (Azul, Naranja), en el extremo oeste de su carril mirando al este")]
        [SerializeField] private Transform[] teamSpawns = new Transform[2];
        [Tooltip("Z del centro del carril de cada equipo")]
        [SerializeField] private float[] laneZ = { 4.5f, -4.5f };
        [Tooltip("X de los dos extremos del carril (oeste, este): el borde de la zona de relevo")]
        [SerializeField] private Vector2 laneEnds = new Vector2(-14f, 14f);
        [SerializeField] private GameObject beansPrefab;
        [Tooltip("X de los frijoles de cada carril (recargan al de turno)")]
        [SerializeField] private float[] beanXs = { -6f, 6f };
        [SerializeField] private Material[] teamMaterials = new Material[0];
        [Tooltip("Modelo de mini balsa de cada equipo (se tiñe del color del equipo)")]
        [SerializeField] private GameObject[] teamModels = new GameObject[2];
        [Tooltip("Provisional: una balsa de 2 m con un solo animal empujando casi no avanza; la del relevo es más chica")]
        [SerializeField] private float raftRadius = 1.4f;

        private readonly List<int> crew = new List<int>();
        private readonly List<int>[] members = { new List<int>(), new List<int>() };
        private readonly RaftController[] teamRafts = new RaftController[2];
        private readonly int[] legsDone = new int[2];
        private readonly float[] finishTime = { -1f, -1f };
        private readonly List<PowerUpBase> beans = new List<PowerUpBase>();
        private readonly List<float> beanRespawn = new List<float>();
        private readonly List<int> beanTeam = new List<int>();
        private readonly Transform[] rings = new Transform[2];
        private readonly Transform[] ringHolder = new Transform[2];
        private readonly float[] ringHeight = new float[2];
        private int[] teamOf = new int[0];
        private int winner = -2;

        public RaftController TeamRaft(int team) => teamRafts[team];
        public int LegsDone(int team) => legsDone[team];
        public int TeamOf(int player) => teamOf[player];
        public int Relays { get; private set; }
        public int BeansTaken { get; private set; }
        public bool HasFinished(int team) => finishTime[team] >= 0f;
        // Jugador de turno del equipo (índice de players).
        public int Active(int team) => members[team].Count > 0 ? members[team][legsDone[team] % members[team].Count] : -1;
        public float LegLength => laneEnds.y - laneEnds.x;

        public void ConfigureArena(Transform[] spawns, float[] lanes, Vector2 ends, GameObject beansPickup, float[] beanSpots, Material[] materials,
            GameObject[] models, float radius)
        {
            teamModels = models;
            raftRadius = radius;
            teamSpawns = spawns;
            laneZ = lanes;
            laneEnds = ends;
            beansPrefab = beansPickup;
            beanXs = beanSpots;
            teamMaterials = materials;
        }

        private void OnEnable() => GameEvents.OnPowerUp += OnPowerUp;
        private void OnDisable() => GameEvents.OnPowerUp -= OnPowerUp;

        // Un animal solo no mueve una balsa grande con un tanque (provisional): el frijol de su carril recarga al de turno
        // aunque lo agarre el compañero que descansa.
        private void OnPowerUp(PowerUpData powerUp, PlayerAvatar taker)
        {
            int player = IndexOf(taker);
            if (player < 0 || State != PartyState.Playing)
                return;
            BeansTaken++;
            int active = Active(teamOf[player]);
            if (active >= 0 && avatars[active] != null)
                avatars[active].Gas.SetFraction(1f);
        }

        protected override void Spawn()
        {
            teamOf = new int[players.Count];
            for (int i = 0; i < players.Count; i++)
            {
                teamOf[i] = i % 2;
                members[teamOf[i]].Add(i);
            }
            for (int team = 0; team < 2; team++)
            {
                crew.Clear();
                crew.AddRange(members[team]);
                teamRafts[team] = SpawnRaft(teamSpawns[team].position, teamSpawns[team].rotation, crew, raftRadius,
                    team < teamModels.Length ? teamModels[team] : null);
                MiniRaft.Tint(teamRafts[team], BalsaGolGame.TeamColors[team]);
                var material = team < teamMaterials.Length ? teamMaterials[team] : null;
                rings[team] = MakeRing(material);
                if (beansPrefab == null)
                    continue;
                foreach (float x in beanXs)
                {
                    beans.Add(Instantiate(beansPrefab, BeanPoint(team, x), Quaternion.identity, transform).GetComponent<PowerUpBase>());
                    beanRespawn.Add(-1f);
                    beanTeam.Add(team);
                }
            }
            for (int team = 0; team < 2; team++)
                AttachRing(team);
        }

        private Vector3 BeanPoint(int team, float x) => transform.position + new Vector3(x, 0.6f, laneZ[team]);

        // Anillo del color del equipo sobre la cabeza del que está de turno (sin colisión).
        private Transform MakeRing(Material material)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "RelayRing";
            ring.transform.SetParent(transform, false);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.localScale = new Vector3(0.7f, 0.04f, 0.7f);
            if (material != null)
                ring.GetComponent<MeshRenderer>().sharedMaterial = material;
            return ring.transform;
        }

        // Como el coco de Coco Caliente: sigue al de turno a una altura fija sobre su cabeza (medida al pasarle el turno).
        private void AttachRing(int team)
        {
            int active = Active(team);
            if (rings[team] == null || active < 0 || avatars[active] == null)
                return;
            var avatar = avatars[active].transform;
            float top = 1.6f;
            foreach (var renderer in avatar.GetComponentsInChildren<Renderer>())
            {
                if (renderer.transform != rings[0] && renderer.transform != rings[1])
                    top = Mathf.Max(top, renderer.bounds.max.y - avatar.position.y);
            }
            ringHolder[team] = avatar;
            ringHeight[team] = Mathf.Min(top, 3.5f) + RING_ABOVE_HEAD;
        }

        private void LateUpdate()
        {
            for (int team = 0; team < 2; team++)
            {
                if (rings[team] == null || ringHolder[team] == null)
                    continue;
                bool show = !HasFinished(team) && ringHolder[team].gameObject.activeInHierarchy;
                if (rings[team].gameObject.activeSelf != show)
                    rings[team].gameObject.SetActive(show);
                rings[team].SetPositionAndRotation(ringHolder[team].position + Vector3.up * ringHeight[team], Quaternion.identity);
            }
        }

        protected override void OnPlay()
        {
            ApplyTurns();
            for (int team = 0; team < 2; team++)
                SeatTeam(team);
        }

        // El de turno a popa (su chorro empuja hacia el extremo que toca) y los que descansan a proa. Si no, el que descansa
        // ocupaba la popa, el de turno no podía cruzarlo y empujaba en diagonal hasta pegar la balsa a la pared.
        private void SeatTeam(int team)
        {
            var raft = teamRafts[team];
            var seats = raft.GetComponent<RaftSeats>();
            bool eastbound = legsDone[team] % 2 == 0;
            var back = eastbound ? Vector3.left : Vector3.right;
            int active = Active(team);
            int resting = 0;
            foreach (int player in members[team])
            {
                var seat = avatars[player] != null ? avatars[player].GetComponent<PlayerSeat>() : null;
                if (seat != null && seat.IsSeated)
                    seat.Leave();
            }
            foreach (int player in members[team])
            {
                var avatar = avatars[player];
                if (avatar == null || avatar.GetComponent<AvatarFall>().IsOverboard)
                    continue;
                var outward = player == active ? back : Quaternion.Euler(0f, 30f * resting++, 0f) * -back;
                var local = raft.transform.InverseTransformDirection(outward);
                avatar.GetComponent<PlayerSeat>().Sit(seats, Mathf.Repeat(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, 360f));
            }
        }

        // Solo el de turno puede moverse y tirarse pedos; los demás descansan y recuperan gas.
        private void ApplyTurns()
        {
            for (int team = 0; team < 2; team++)
            {
                int active = Active(team);
                bool done = HasFinished(team);
                foreach (int player in members[team])
                {
                    if (avatars[player] != null)
                        avatars[player].InputLocked = done || player != active;
                }
            }
        }

        protected override void Tick(float deltaTime)
        {
            for (int team = 0; team < 2; team++)
            {
                if (!HasFinished(team))
                    CheckLeg(team);
                ReturnFromWater(team);
            }
            RespawnBeans();
            if (HasFinished(0) || HasFinished(1))
                Finish();
        }

        private void CheckLeg(int team)
        {
            float x = teamRafts[team].Body.position.x - transform.position.x;
            bool eastbound = legsDone[team] % 2 == 0;
            bool arrived = eastbound ? x >= laneEnds.y : x <= laneEnds.x;
            if (!arrived)
                return;
            legsDone[team]++;
            for (int i = 0; i < players.Count; i++)
                scores[i] = legsDone[teamOf[i]];
            NotifyScores();
            if (Services.IsReady && Services.Audio != null)
                Services.Audio.Play(SoundId.Checkpoint, teamRafts[team].Body.position);
            if (legsDone[team] >= data.relayLegs)
            {
                finishTime[team] = Elapsed;
                ApplyTurns();
                return;
            }
            Relays++;
            Announce("party.relay_pass");
            ApplyTurns();
            SeatTeam(team);
            AttachRing(team);
        }

        // Provisional: el de turno que cae al agua vuelve a la balsa a los 4 s (si no, el equipo queda parado).
        private void ReturnFromWater(int team)
        {
            foreach (int player in members[team])
            {
                var avatar = avatars[player];
                if (avatar == null)
                    continue;
                var fall = avatar.GetComponent<AvatarFall>();
                if (fall.IsOverboard && fall.TimeOverboard >= OVERBOARD_RETURN)
                    fall.ReturnToRaft();
            }
        }

        private void RespawnBeans()
        {
            int perTeam = beanXs.Length;
            for (int i = 0; i < beans.Count; i++)
            {
                if (!beans[i].IsCollected)
                    continue;
                if (beanRespawn[i] < 0f)
                    beanRespawn[i] = Elapsed + data.pickupRespawnSeconds;
                else if (Elapsed >= beanRespawn[i])
                {
                    beanRespawn[i] = -1f;
                    beans[i].Recycle(BeanPoint(beanTeam[i], beanXs[i % perTeam]));
                }
            }
        }

        // Tramos completos más los metros del tramo en curso.
        public float Progress(int team)
        {
            if (teamRafts[team] == null)
                return 0f;
            float x = Mathf.Clamp(teamRafts[team].Body.position.x - transform.position.x, laneEnds.x, laneEnds.y);
            float partial = legsDone[team] % 2 == 0 ? x - laneEnds.x : laneEnds.y - x;
            return legsDone[team] * LegLength + (HasFinished(team) ? 0f : partial);
        }

        protected override void TimeUp()
        {
            Announce("party.time_up");
            Finish();
        }

        private int Winner()
        {
            if (winner != -2)
                return winner;
            if (HasFinished(0) != HasFinished(1))
                return HasFinished(0) ? 0 : 1;
            if (HasFinished(0))
                return finishTime[0] <= finishTime[1] ? 0 : 1;
            float a = Progress(0), b = Progress(1);
            return Mathf.Abs(a - b) < 0.5f ? -1 : (a > b ? 0 : 1);
        }

        // El equipo ganador queda 1.º y el otro detrás (2 vs 2: 1.º y 3.º); empate: todos 1.º.
        protected override int[] ComputeRanks()
        {
            winner = Winner();
            var keys = new int[players.Count];
            for (int i = 0; i < players.Count; i++)
                keys[i] = winner < 0 || teamOf[i] == winner ? 1 : 0;
            return PartyCup.Rank(keys);
        }

        protected override void AnnounceWinner()
        {
            if (winner < 0)
                Announce("party.draw");
            else
                Announce("party.winner", BalsaGolGame.TeamName(winner));
        }

        // ---------------------------------------------------------------- HUD
        public override void FillBoard(List<PartyHud.Entry> board)
        {
            var table = UI.LocalizedText.Table;
            for (int team = 0; team < 2; team++)
            {
                int leg = Mathf.Min(legsDone[team] + 1, data.relayLegs);
                string value = table != null ? table.Format("party.leg", leg, data.relayLegs) : leg + "/" + data.relayLegs;
                board.Add(new PartyHud.Entry { Color = BalsaGolGame.TeamColors[team], Label = BalsaGolGame.TeamName(team), Value = value });
            }
        }

        public override string ResultText(int player)
        {
            int team = teamOf[player];
            if (!HasFinished(team))
                return legsDone[team] + "/" + data.relayLegs;
            float t = finishTime[team];
            int minutes = Mathf.FloorToInt(t / 60f);
            return minutes + ":" + (t - minutes * 60f).ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        // ---------------------------------------------------------------- bots
        // Al centro del carril en el extremo que toca (un poco más allá, para entrar de lleno en la zona de relevo).
        public override bool TryGetHeading(BotBrain bot, Vector3 raftPosition, out Vector3 heading)
        {
            heading = Vector3.zero;
            int me = IndexOf(bot.Avatar);
            if (me < 0)
                return false;
            int team = teamOf[me];
            bool eastbound = legsDone[team] % 2 == 0;
            float endX = (eastbound ? laneEnds.y + 2f : laneEnds.x - 2f) + transform.position.x;
            var target = new Vector3(endX, raftPosition.y, transform.position.z + laneZ[team]);
            heading = Flat(target - raftPosition);
            if (heading.sqrMagnitude < 0.01f)
                heading = eastbound ? Vector3.right : Vector3.left;
            heading.Normalize();
            return true;
        }
    }
}
