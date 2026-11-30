using System.Collections.Generic;
using UnityEngine;

namespace GasSafari.Modes
{
    // Balsa-Gol (docs/06 §1): 2 balsas (1 vs 1 o 2 vs 2) empujan una pelota de playa gigante a la portería rival.
    // 3 min o 5 goles. Equipos: J1 y J3 en la balsa azul, J2 y J4 en la naranja. Empate si el tiempo acaba igualado.
    public partial class BalsaGolGame : PartyGameBase
    {
        public static readonly Color[] TeamColors = { new Color(0.2f, 0.55f, 1f), new Color(1f, 0.55f, 0.12f) };
        private static readonly string[] TeamKeys = { "party.team.blue", "party.team.orange" };

        [Tooltip("Salida de cada equipo, mirando al centro")]
        [SerializeField] private Transform[] teamSpawns = new Transform[2];
        [SerializeField] private Transform ballSpawn;
        [SerializeField] private PartyBall ball;
        [SerializeField] private GoalZone[] goals = new GoalZone[2];
        [Tooltip("Mitad de la cancha donde pueden ir los bots (m)")]
        [SerializeField] private Vector2 fieldHalf = new Vector2(18f, 10f);
        [Tooltip("Color de cada equipo para la bandera de su balsa")]
        [SerializeField] private Material[] teamMaterials = new Material[2];

        private readonly int[] goalsFor = new int[2];
        private readonly List<int> crew = new List<int>();
        private readonly Raft.RaftController[] teamRafts = new Raft.RaftController[2];
        private int[] teamOf = new int[0];
        private float goalPause;
        private float stallTimer;
        private Vector3 stallFrom;
        public PartyBall Ball => ball;
        public int GoalsOf(int team) => goalsFor[team];
        public int TeamOf(int player) => teamOf[player];
        public Raft.RaftController TeamRaft(int team) => teamRafts[team];
        public bool IsGoalPause => goalPause > 0f;
        public int NeutralDrops { get; private set; }

        public void ConfigureArena(Transform[] spawns, Transform ballStart, PartyBall partyBall, GoalZone[] goalZones, Material[] materials)
        {
            teamMaterials = materials;
            teamSpawns = spawns;
            ballSpawn = ballStart;
            ball = partyBall;
            goals = goalZones;
        }

        private void OnEnable()
        {
            foreach (var goal in goals)
            {
                if (goal != null)
                    goal.BallEntered += OnGoal;
            }
        }

        private void OnDisable()
        {
            foreach (var goal in goals)
            {
                if (goal != null)
                    goal.BallEntered -= OnGoal;
            }
        }

        protected override void Spawn()
        {
            teamOf = new int[players.Count];
            for (int i = 0; i < players.Count; i++)
            {
                teamOf[i] = i % 2;
                botCrew[teamOf[i]] &= players[i].IsBot;
            }
            for (int team = 0; team < 2; team++)
            {
                crew.Clear();
                for (int i = 0; i < players.Count; i++)
                {
                    if (teamOf[i] == team)
                        crew.Add(i);
                }
                teamRafts[team] = SpawnRaft(teamSpawns[team].position, teamSpawns[team].rotation, crew);
                if (team < teamMaterials.Length && teamMaterials[team] != null)
                    AddFlag(teamRafts[team].transform, teamMaterials[team]);
            }
            ball.Setup(data.ballRadius, data.ballMass);
            ball.ResetTo(ballSpawn.position);
            StartBotAttack(Random.Range(0, 2));
        }

        // Bandera del color del equipo en el centro de la balsa (sin colisión): se distingue cuál es cuál desde la cámara.
        private static void AddFlag(Transform raft, Material material)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "TeamFlag";
            Destroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(raft, false);
            pole.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            pole.transform.localScale = new Vector3(0.08f, 1.1f, 0.08f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = material;
            var cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cloth.name = "Cloth";
            Destroy(cloth.GetComponent<Collider>());
            cloth.transform.SetParent(raft, false);
            cloth.transform.localPosition = new Vector3(0f, 1.95f, 0.45f);
            cloth.transform.localScale = new Vector3(0.05f, 0.55f, 0.85f);
            cloth.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void OnGoal(GoalZone zone)
        {
            if (State != PartyState.Playing || goalPause > 0f)
                return;
            int scorer = 1 - zone.Team;
            goalsFor[scorer]++;
            for (int i = 0; i < players.Count; i++)
                scores[i] = goalsFor[teamOf[i]];
            NotifyScores();
            Announce("party.goal_shout");
            if (data.targetScore > 0 && goalsFor[scorer] >= data.targetScore)
            {
                Finish();
                return;
            }
            goalPause = data.goalPauseSeconds;
            attackingTeam = zone.Team;
            SetLocked(true);
        }

        protected override void Tick(float deltaTime)
        {
            if (goalPause <= 0f)
            {
                UpdateBotAttack(deltaTime);
                CheckStall(deltaTime);
                return;
            }
            goalPause -= deltaTime;
            if (goalPause > 0f)
                return;
            Kickoff();
            SetLocked(false);
        }

        // Provisional (docs/06 no lo define): pelota atascada contra un borde o un poste → vuelve al centro.
        private void CheckStall(float deltaTime)
        {
            // Se mide el desplazamiento y no la velocidad: la pelota cabecea al flotar aunque esté atrapada contra un borde.
            stallTimer += deltaTime;
            if (data.ballStallSeconds <= 0f || stallTimer < data.ballStallSeconds)
                return;
            stallTimer = 0f;
            var position = Flat(ball.transform.position);
            bool stuck = (position - stallFrom).magnitude < data.ballStallDistance;
            stallFrom = position;
            if (!stuck)
                return;
            NeutralDrops++;
            // Un poco corrida del centro: si no, las dos balsas vuelven a chocar de frente sobre ella.
            ball.ResetTo(ballSpawn.position + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-5f, 5f)));
            stallFrom = Flat(ball.transform.position);
            StartBotAttack(1 - attackingTeam);
            Announce("party.ball_reset");
        }

        // Saque: balsas en su salida y pelota al centro.
        private void Kickoff()
        {
            for (int team = 0; team < 2; team++)
                ResetRaft(teamRafts[team], teamSpawns[team].position, teamSpawns[team].rotation);
            ball.ResetTo(ballSpawn.position);
            StartBotAttack(attackingTeam);
            stallTimer = 0f;
            stallFrom = Flat(ballSpawn.position);
        }

        protected override void AnnounceWinner()
        {
            if (goalsFor[0] == goalsFor[1])
                Announce("party.draw");
            else
                Announce("party.winner", TeamName(goalsFor[0] > goalsFor[1] ? 0 : 1));
        }

        public static string TeamName(int team)
        {
            var table = UI.LocalizedText.Table;
            return table != null ? table.Get(TeamKeys[team]) : TeamKeys[team];
        }

        public override void FillBoard(List<PartyHud.Entry> board)
        {
            for (int team = 0; team < 2; team++)
                board.Add(new PartyHud.Entry { Color = TeamColors[team], Label = TeamName(team), Value = goalsFor[team].ToString() });
        }

        public override string ResultText(int player)
        {
            int team = teamOf[player];
            return goalsFor[team] + " - " + goalsFor[1 - team];
        }
    }
}
