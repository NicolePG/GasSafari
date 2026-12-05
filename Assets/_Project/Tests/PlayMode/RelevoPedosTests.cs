using System.Collections;
using GasSafari.Modes;
using GasSafari.Raft;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // M10-02 Relevo de Pedos (docs/06 §1, provisional): 2 vs 2 con bots, una balsa por equipo en su carril. En cada tramo
    // solo uno de cada balsa puede actuar; al llegar al extremo pasa el relevo. Gana el equipo que termina los 4 tramos.
    public class RelevoPedosTests
    {
        private PartyTestRig rig;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            rig = new PartyTestRig();
            yield return rig.SetUp("relay", 4, null);
        }

        [UnityTearDown]
        public IEnumerator TearDown() => rig.TearDown();

        [UnityTest]
        public IEnumerator Bots_TakeTurns_PassTheRelay_AndTheWinningTeamTakesFirst()
        {
            var game = (RelevoPedosGame)rig.Game;
            Assert.AreEqual(4, game.Players.Count);
            Assert.AreEqual(2, game.Rafts.Count, "una balsa por equipo");
            for (int team = 0; team < 2; team++)
                Assert.AreEqual(2, game.TeamRaft(team).GetComponent<RaftSeats>().Crew.Count, "dos animales por balsa");

            bool turnsOk = true;
            yield return rig.PlayToResults(20f, 110f, () =>
            {
                if (game.State != PartyState.Playing)
                    return;
                for (int team = 0; team < 2; team++)
                {
                    int active = game.Active(team);
                    var body = game.TeamRaft(team).Body;
                    Debug.Log("RELAYSAMPLE t=" + game.Elapsed.ToString("0") + " equipo=" + team + " x=" + body.position.x.ToString("0.0") + " v=" + body.velocity.x.ToString("0.0")
                        + " tramos=" + game.LegsDone(team) + " gas=" + game.Avatars[active].Gas.Normalized.ToString("0.00") + " sentado=" + game.Avatars[active].GetComponent<PlayerSeat>().IsSeated);
                }
                for (int team = 0; team < 2; team++)
                {
                    if (game.HasFinished(team))
                        continue;
                    int unlocked = 0;
                    for (int i = 0; i < game.Players.Count; i++)
                    {
                        if (game.TeamOf(i) == team && !game.Avatars[i].InputLocked)
                        {
                            unlocked++;
                            turnsOk &= i == game.Active(team);
                        }
                    }
                    turnsOk &= unlocked == 1;
                }
            });

            Debug.Log("RELAYTEST tramos=" + game.LegsDone(0) + "-" + game.LegsDone(1) + " relevos=" + game.Relays + " frijoles=" + game.BeansTaken);
            Assert.IsTrue(turnsOk, "en cada tramo solo uno de la balsa puede actuar");
            Assert.GreaterOrEqual(game.Relays, 3, "pasan el relevo");
            Assert.IsTrue(game.HasFinished(0) || game.HasFinished(1), "un equipo termina los 4 tramos");
            int winner = game.HasFinished(0) ? 0 : 1;
            for (int i = 0; i < game.Players.Count; i++)
                Assert.AreEqual(game.TeamOf(i) == winner ? 1 : 3, game.Ranks[i], "ganadores 1.º y perdedores 3.º");
            rig.AssertScored();
        }
    }
}
