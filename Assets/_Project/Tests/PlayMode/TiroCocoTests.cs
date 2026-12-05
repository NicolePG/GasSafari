using System.Collections;
using GasSafari.Modes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // M10-02 Tiro al Coco (docs/06 §1, provisional): 4 bots en mini balsas amarradas apuntan con el asiento y la
    // puntería del pedo y disparan cocos a la feria; derribar un coco da 1 punto y el dorado 3. Aquí 40 s.
    public class TiroCocoTests
    {
        private PartyTestRig rig;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            rig = new PartyTestRig();
            yield return rig.SetUp("shot", 4, data => data.durationSeconds = 40f);
        }

        [UnityTearDown]
        public IEnumerator TearDown() => rig.TearDown();

        [UnityTest]
        public IEnumerator Bots_AimAndShoot_KnockDownCoconuts_AndTheGameRanksEveryone()
        {
            var game = (TiroCocoGame)rig.Game;
            Assert.AreEqual(4, game.Players.Count);
            Assert.AreEqual(4, game.Rafts.Count, "una mini balsa por jugador");
            Assert.AreEqual(9, game.Targets.Count, "8 cocos y el dorado");
            var homes = new Vector3[game.Rafts.Count];
            for (int i = 0; i < homes.Length; i++)
                homes[i] = game.Rafts[i].Body.position;

            float maxDrift = 0f;
            yield return rig.PlayToResults(12f, 60f, () =>
            {
                for (int i = 0; i < homes.Length; i++)
                    maxDrift = Mathf.Max(maxDrift, PartyGameBase.Flat(game.Rafts[i].Body.position - homes[i]).magnitude);
            });

            Debug.Log("SHOTTEST disparos=" + game.ShotsFired + " aciertos=" + game.Hits + " dorados=" + game.GoldenHits + " deriva=" + maxDrift.ToString("0.00"));
            Assert.GreaterOrEqual(game.ShotsFired, 12, "los bots disparan");
            Assert.GreaterOrEqual(game.Hits, 4, "y derriban cocos");
            int sum = 0;
            foreach (int s in game.Scores)
                sum += s;
            Assert.AreEqual(game.Hits - game.GoldenHits + game.GoldenHits * rig.Data.goldenPoints, sum, "1 punto por coco y 3 por el dorado");
            Assert.Less(maxDrift, 3f, "las balsas siguen amarradas a su puesto");
            rig.AssertScored();
        }
    }
}
