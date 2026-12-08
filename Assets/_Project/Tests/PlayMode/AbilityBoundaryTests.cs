using System.Collections;
using GasSafari.Abilities;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.Raft;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public class AbilityBoundaryTests
    {
        public static readonly string[] Animals = { "Alex", "Marty", "Melman", "Gloria", "Julien" };
        private RaftTestRig rig;
        private GameObject obstacle;
        private GameObject anchor;
        private GameObject flowObject;

        [UnityTest]
        public IEnumerator AtMaximumSpeed_AbilityKeepsRaftOnWater([ValueSource(nameof(Animals))] string animal) =>
            Check(animal, false);

        [UnityTest]
        public IEnumerator AtMaximumSpeed_AbilityDoesNotCrossWall([ValueSource(nameof(Animals))] string animal) =>
            Check(animal, true);

        [UnityTest]
        public IEnumerator AbilityDoesNotCloseAnAuthoredAbyss()
        {
            rig = new RaftTestRig(new Vector3(0f, 0.3f, -4f));
            rig.Water.transform.localScale = new Vector3(12f, 1f, 4f);
            rig.Water.transform.position = Vector3.back * 20f;
            obstacle = new GameObject("AuthoredAbyss", typeof(Abyss));
            obstacle.layer = GameLayers.Hazard;
            obstacle.transform.position = new Vector3(0f, -10f, 5f);
            var hitbox = obstacle.GetComponent<BoxCollider>();
            hitbox.size = new Vector3(20f, 2f, 10f);
            hitbox.isTrigger = true;

            var command = rig.AddAvatar(180f, "Marty");
            yield return new WaitForFixedUpdate();
            var body = rig.Get<Rigidbody>();
            body.velocity = Vector3.forward * rig.Balance.maxWaterSpeed;
            command.Command.AbilityPresses++;
            yield return new WaitForSeconds(0.65f);
            Assert.Greater(body.position.z, 0.25f, "el abismo debe seguir siendo transitable");
        }

        private IEnumerator Check(string animal, bool wall)
        {
            rig = new RaftTestRig(new Vector3(0f, 0.3f, -4f));
            if (wall)
            {
                obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obstacle.name = "ThinWall";
                obstacle.layer = GameLayers.Environment;
                obstacle.transform.position = Vector3.up * 1.2f;
                obstacle.transform.localScale = new Vector3(25f, 4f, 0.3f);
            }
            else
            {
                rig.Water.transform.localScale = new Vector3(12f, 1f, 4f);
                rig.Water.transform.position = Vector3.back * 20f;
            }

            if (animal == "Alex")
                rig.Get<Rigidbody>().rotation = Quaternion.Euler(0f, 180f, 0f);
            var command = rig.AddAvatar(180f, animal);
            var runner = command.GetComponent<AbilityRunner>();
            if (animal == "Melman")
            {
                anchor = new GameObject("Anchor", typeof(Anchor));
                anchor.transform.position = new Vector3(2f, 0.6f, -2f);
            }
            if (animal == "Gloria")
            {
                flowObject = new GameObject("AbilityBoundaryFlow");
                var flow = flowObject.AddComponent<FlowSpline>();
                flow.SetPath(new[] { Vector3.back * 12f, Vector3.forward * 12f }, new[] { 0f, 0f }, 20f);
                rig.Get<RaftFlowReceiver>().SetFlow(flow);
            }

            yield return new WaitForFixedUpdate();
            var body = rig.Get<Rigidbody>();
            command.Command.AbilityHeld = true;
            body.velocity = Vector3.forward * rig.Balance.maxWaterSpeed;
            command.Command.AbilityPresses++;
            yield return null;
            Assert.IsFalse(runner.Cooldown.IsReady, animal + " activó su habilidad");
            for (int i = 0; i < 32; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.Less(body.position.z, wall ? -0.15f : 0f,
                    $"{animal}, paso {i}, balsa={body.position}, velocidad={body.velocity}");
            }
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            rig?.Destroy();
            Object.Destroy(obstacle);
            Object.Destroy(anchor);
            Object.Destroy(flowObject);
            yield return null;
        }
    }
}
