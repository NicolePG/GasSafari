using System.Collections;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Modes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // PRE-03: tres partidas completas de Balsa-Gol con cuatro bots, reglas, puestos y puntos de Fiesta.
    public class BalsaGolTests
    {
        private PartyTestRig rig;
        private static readonly int[] Seeds = { 29, 40, 41 };
        private Random.State randomBefore;
        private DifficultyData previousDifficulty;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return rig.TearDown();
            Services.Session.Difficulty = previousDifficulty;
            Random.state = randomBefore;
        }

        [UnityTest]
        public IEnumerator Bots_PlayTwoVsTwo_ScoreGoals_AndTheGameRanksEveryone([ValueSource(nameof(Seeds))] int seed)
        {
            randomBefore = Random.state;
            Random.InitState(seed);
            previousDifficulty = Services.Session.Difficulty;
            rig = new PartyTestRig();
            rig.Prepare(4);
            Services.Session.Difficulty = Progression.GameCatalog.Instance.FindDifficulty("Normal");
            yield return rig.Load("goal", null);
            var game = (BalsaGolGame)rig.Game;
            Assert.AreEqual(4, game.Players.Count);
            foreach (var player in game.Players)
                Assert.IsTrue(player.IsBot);
            Assert.AreEqual(2, game.Rafts.Count, "una balsa por equipo");
            Assert.AreEqual(2, game.TeamRaft(0).GetComponent<Raft.RaftSeats>().Crew.Count);
            Assert.AreEqual(2, game.TeamRaft(1).GetComponent<Raft.RaftSeats>().Crew.Count);
            Assert.AreNotEqual(game.TeamOf(0), game.TeamOf(1), "J1 y J2 en equipos distintos");

            int emptyTanks = 0;
            void OnGasEmpty(PlayerAvatar _) => emptyTanks++;
            GameEvents.OnGasEmpty += OnGasEmpty;
            try
            {
                yield return rig.PlayToResults(-1f, 120f, () =>
                {
                    var ball = game.Ball.transform.position;
                    string line = $"PARTYGOL t={game.Elapsed:0} pelota=({ball.x:0.0}, {ball.z:0.0})";
                    for (int team = 0; team < 2; team++)
                    {
                        var raft = game.TeamRaft(team);
                        float gas = 0f;
                        foreach (var seat in raft.GetComponent<Raft.RaftSeats>().Crew)
                            gas += seat.Avatar.Gas.Gas;
                        var position = raft.transform.position;
                        line += $" e{team} pos=({position.x:0.0}, {position.z:0.0}) v={raft.Body.velocity.magnitude:0.0} gas={gas:0}";
                    }
                    Debug.Log(line);
                });
            }
            finally
            {
                GameEvents.OnGasEmpty -= OnGasEmpty;
            }

            int goals = game.GoalsOf(0) + game.GoalsOf(1);
            Debug.Log($"PARTYTEST BalsaGol semilla={seed} goles={game.GoalsOf(0)}-{game.GoalsOf(1)} saques neutrales={game.NeutralDrops} tanques vacíos={emptyTanks}");
            Assert.GreaterOrEqual(goals, 3, "los bots meten al menos tres goles por partida");
            Assert.Zero(emptyTanks, "los bots mantienen una reserva de gas");
            Assert.IsTrue(game.GoalsOf(0) >= 5 || game.GoalsOf(1) >= 5 || game.Elapsed >= 180f, "termina por 5 goles o por tiempo");
            rig.AssertScored();
            for (int i = 0; i < game.Players.Count; i++)
                Assert.AreEqual(game.GoalsOf(game.TeamOf(i)), game.Scores[i], "cada jugador tiene los goles de su equipo");
            if (game.GoalsOf(0) != game.GoalsOf(1))
            {
                int winner = game.GoalsOf(0) > game.GoalsOf(1) ? 0 : 1;
                for (int i = 0; i < game.Players.Count; i++)
                    Assert.AreEqual(game.TeamOf(i) == winner ? 1 : 3, game.Ranks[i], "ganadores 1.º, perdedores 3.º");
            }
        }
    }
}
