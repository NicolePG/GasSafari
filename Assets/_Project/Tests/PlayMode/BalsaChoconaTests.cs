using System.Collections;
using GasSafari.Modes;
using GasSafari.Raft;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // M10-02 Balsa Chocona (docs/06 §1, provisional): 4 bots en mini balsas se persiguen y chocan; cada choque fuerte da
    // un punto al que embiste y tira al agua al chocado, que vuelve a su balsa. Al acabarse el tiempo (aquí 40 s) se
    // reparten los puntos de la Fiesta.
    public class BalsaChoconaTests
    {
        private PartyTestRig rig;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            rig = new PartyTestRig();
            yield return rig.SetUp("bump", 4, data => data.durationSeconds = 40f);
        }

        [UnityTearDown]
        public IEnumerator TearDown() => rig.TearDown();

        [UnityTest]
        public IEnumerator Bots_RamEachOther_ScoreBumps_AndTheGameRanksEveryone()
        {
            var game = (BalsaChoconaGame)rig.Game;
            Assert.AreEqual(4, game.Players.Count);
            Assert.AreEqual(4, game.Rafts.Count, "una mini balsa por jugador");
            foreach (var raft in game.Rafts)
            {
                Assert.AreEqual(1f, raft.Radius, 1e-4f, "mini balsa de 1 m");
                Assert.AreEqual(1, raft.GetComponent<RaftSeats>().Crew.Count);
                Assert.IsNotNull(raft.GetComponent<RaftBumper>(), "avisa los choques");
            }
            Assert.AreEqual(rig.Data.bumpBeans, game.Beans.Count, "frijoles flotando");

            yield return rig.PlayToResults(15f, 60f);

            Debug.Log("BUMPTEST choques=" + game.Bumps + " caidas=" + game.Knockouts);
            Assert.GreaterOrEqual(game.Bumps, 3, "los bots se chocan");
            int sum = 0;
            foreach (int s in game.Scores)
                sum += s;
            Assert.AreEqual(game.Bumps, sum, "cada choque es un punto para el que embiste");
            Assert.Greater(game.Knockouts, 0, "el chocado sale al agua");
            rig.AssertScored();
        }
    }
}
