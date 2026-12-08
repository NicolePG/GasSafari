using System.Collections;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Raft;
using GasSafari.Team;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public class SuperFartTests
    {
        public static readonly bool[] Banks = { false, true };
        private RaftTestRig rig;
        private ScriptedCommandSource a;
        private ScriptedCommandSource b;
        private TeamMeter meter;
        private Rigidbody body;
        private float lastPower;
        private int launches;
        private GameObject wall;
        private GameObject landingWater;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            rig = new RaftTestRig(new Vector3(0f, 0.2f, 0f));
            a = rig.AddAvatar(150f);
            b = rig.AddAvatar(210f);
            meter = rig.Get<TeamMeter>();
            body = rig.Get<Rigidbody>();
            launches = 0;
            GameEvents.OnSuperFart += OnSuper;
            yield return new WaitForSeconds(0.5f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameEvents.OnSuperFart -= OnSuper;
            yield return new WaitForSecondsRealtime(1f);
            Object.Destroy(wall);
            Object.Destroy(landingWater);
            rig.Destroy();
        }

        private void OnSuper(float power)
        {
            launches++;
            lastPower = power;
        }

        [UnityTest]
        public IEnumerator AllPress_FullPowerLaunchAndSlowMotion()
        {
            meter.Set(meter.Max);
            a.Command.SuperHeld = true;
            b.Command.SuperHeld = true;
            yield return null;
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, launches);
            Assert.AreEqual(1f, lastPower, 0.001f);
            Assert.AreEqual(0f, meter.Value);
            Assert.AreEqual(rig.Balance.superFartForward, body.velocity.z, 1.5f);
            Assert.AreEqual(rig.Balance.superFartUp, body.velocity.y, 1.5f);
            Assert.AreEqual(rig.Balance.superFartSlowMoScale, Time.timeScale, 0.001f);

            yield return new WaitForSecondsRealtime(rig.Balance.superFartSlowMoDuration + 0.1f);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator OnePress_HalfPowerAfterWindow()
        {
            meter.Set(meter.Max);
            a.Command.SuperHeld = true;
            yield return new WaitForSeconds(rig.Balance.superFartWindow * 0.5f);
            Assert.AreEqual(0, launches);

            yield return new WaitForSeconds(rig.Balance.superFartWindow * 0.6f);
            Assert.AreEqual(1, launches);
            Assert.AreEqual(0.5f, lastPower, 0.001f);
        }

        [UnityTest]
        public IEnumerator MeterNotFull_NoLaunch()
        {
            meter.Set(meter.Max - 1f);
            a.Command.SuperHeld = true;
            b.Command.SuperHeld = true;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, launches);
        }

        [UnityTest]
        public IEnumerator SuperJumpStopsAtBank([ValueSource(nameof(Banks))] bool solid)
        {
            rig.Water.transform.position = Vector3.back * 20f;
            rig.Water.transform.localScale = new Vector3(12f, 1f, 4f);
            if (solid)
            {
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.layer = GameLayers.Environment;
                wall.transform.position = Vector3.up * 4f;
                wall.transform.localScale = new Vector3(25f, 10f, 0.3f);
            }
            body.position = new Vector3(0f, 0.6f, -5f);
            Physics.SyncTransforms();
            body.velocity = Vector3.forward * rig.Balance.maxWaterSpeed;
            meter.Set(meter.Max);
            a.Command.SuperHeld = b.Command.SuperHeld = true;
            yield return null;
            Assert.AreEqual(1, launches);
            bool lifted = false;
            bool landed = false;
            var buoyancy = rig.Get<RaftBuoyancy>();
            float until = Time.time + 3.8f;
            while (Time.time < until)
            {
                yield return new WaitForFixedUpdate();
                Assert.Less(body.position.z, solid ? -0.15f : 0f);
                lifted |= body.position.y > 1f;
                landed |= lifted && !buoyancy.IsAirborne;
            }
            Assert.IsTrue(lifted, "La balsa conserva el salto");
            Assert.IsTrue(landed, "La balsa vuelve a flotar en el cauce");
        }

        [UnityTest]
        public IEnumerator SuperJumpCrossesAnAuthoredGap()
        {
            rig.Water.transform.position = Vector3.back * 20f;
            rig.Water.transform.localScale = new Vector3(12f, 1f, 4f);
            landingWater = GameObject.CreatePrimitive(PrimitiveType.Plane);
            landingWater.layer = GameLayers.Water;
            landingWater.transform.position = Vector3.forward * 30f;
            landingWater.transform.localScale = new Vector3(12f, 1f, 4f);
            wall = new GameObject("AuthoredAbyss", typeof(Abyss));
            wall.layer = GameLayers.Hazard;
            wall.transform.position = new Vector3(0f, -10f, 5f);
            var box = wall.GetComponent<BoxCollider>();
            box.size = new Vector3(20f, 2f, 10f);
            box.isTrigger = true;
            body.position = new Vector3(0f, 0.6f, -4f);
            Physics.SyncTransforms();

            meter.Set(meter.Max);
            a.Command.SuperHeld = b.Command.SuperHeld = true;
            yield return new WaitForSeconds(2.8f);
            Assert.AreEqual(1, launches);
            Assert.Greater(body.position.z, 10f, "el abismo previsto se cruza con el Súper Pedo");
        }
    }
}
