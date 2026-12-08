using System.Collections;
using GasSafari.Characters;
using GasSafari.Raft;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public class FartThrusterTests
    {
        private RaftTestRig rig;
        private ScriptedCommandSource input;
        private GasTank gas;
        private FartThruster thruster;
        private Rigidbody raftBody;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            rig = new RaftTestRig(new Vector3(0f, 0.2f, 0f));
            input = rig.AddAvatar(180f);
            gas = input.GetComponent<GasTank>();
            thruster = input.GetComponent<FartThruster>();
            raftBody = rig.Get<Rigidbody>();
            yield return new WaitForSeconds(0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            rig.Destroy();
        }

        [UnityTest]
        public IEnumerator Puff_PushesTowardBowAndCostsGas()
        {
            input.Command.FartHeld = true;
            yield return null;
            input.Command.FartHeld = false;
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.Greater(raftBody.velocity.z, 1f);
            Assert.AreEqual(gas.Capacity - rig.Balance.puffCost, gas.Gas, 0.01f);
        }

        [UnityTest]
        public IEnumerator TapBetweenFrames_StillPuffs()
        {
            input.Command.FartPresses++;
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.Greater(raftBody.velocity.z, 1f);
            Assert.AreEqual(gas.Capacity - rig.Balance.puffCost, gas.Gas, 0.01f);
        }

        [UnityTest]
        public IEnumerator Blast_HeldOneSecond_DrainsGasAndAccelerates()
        {
            input.Command.FartHeld = true;
            float start = Time.time;
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(thruster.IsBlasting);
            // Un tirón de frame (editor sin foco) alarga la pulsación: el gasto esperado sale del tiempo real mantenido.
            float held = Time.time - start;
            input.Command.FartHeld = false;
            yield return null;

            Assert.IsFalse(thruster.IsBlasting);
            Assert.Greater(raftBody.velocity.z, 3f);
            float expectedSpent = rig.Balance.blastCostPerSecond * (held - rig.Balance.puffMaxPressTime);
            Assert.AreEqual(gas.Capacity - expectedSpent, gas.Gas, 4f);
        }

        [UnityTest]
        public IEnumerator AimRight_TurnsRaftRight()
        {
            input.Command.Aim = 1f;
            input.Command.FartHeld = true;
            yield return new WaitForSeconds(1f);
            input.Command.FartHeld = false;

            Assert.Greater(raftBody.angularVelocity.y, 0.1f);
        }

        // PV-83: el empuje de W/↑ entra en el primer paso físico tras pulsar (sin esperar un paso extra de la balsa).
        [UnityTest]
        public IEnumerator KeyboardDrive_MovesTheRaftOnTheFirstPhysicsStep()
        {
            var seat = input.GetComponent<PlayerSeat>();
            seat.Leave();
            seat.Sit(rig.Get<RaftSeats>(), 90f);
            for (int i = 0; i < 5; i++)
                yield return new WaitForFixedUpdate();
            raftBody.velocity = Vector3.zero;
            input.Command.DriveWithMove = true;
            input.Command.Swim = Vector2.up;
            yield return null;
            Assert.IsTrue(thruster.IsBlasting, "la ráfaga empieza en el mismo frame que se ve la tecla");
            raftBody.velocity = Vector3.zero;
            yield return new WaitForFixedUpdate();
            Assert.Greater(raftBody.velocity.z, 0.05f, "la balsa ya avanza tras un paso físico");
            input.Command.Swim = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator KeyboardMovement_UsesGasToPushForwardAndReverse()
        {
            var seat = input.GetComponent<PlayerSeat>();
            seat.Leave();
            seat.Sit(rig.Get<RaftSeats>(), 90f);
            input.Command.DriveWithMove = true;
            input.Command.Swim = Vector2.up;
            yield return null;
            Assert.IsTrue(thruster.IsBlasting);
            for (int i = 0; i < 12; i++)
                yield return new WaitForFixedUpdate();
            Assert.Greater(raftBody.velocity.z, 0.5f);
            Assert.Less(Mathf.Abs(raftBody.velocity.x), 0.15f);
            Assert.Less(gas.Gas, gas.Capacity);

            input.Command.Swim = Vector2.down;
            raftBody.velocity = Vector3.zero;
            yield return null;
            for (int i = 0; i < 12; i++)
                yield return new WaitForFixedUpdate();
            Assert.Less(raftBody.velocity.z, -0.5f);
        }

        [UnityTest]
        public IEnumerator NoGas_CoughsWithoutThrust()
        {
            int coughs = 0;
            thruster.Coughed += () => coughs++;
            gas.SetFraction(0f);
            input.Command.FartHeld = true;
            yield return null;
            input.Command.FartHeld = false;
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, coughs);
            Assert.IsTrue(thruster.IsCoughing);
            Assert.Less(raftBody.velocity.magnitude, 0.2f);
        }
    }
}
