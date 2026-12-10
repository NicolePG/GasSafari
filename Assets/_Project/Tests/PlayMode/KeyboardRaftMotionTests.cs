using System.Collections;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public class KeyboardRaftMotionTests
    {
        private static readonly string[] Levels = { "W1-1", "W1-2", "W1-3", "W2-1", "W4-1" };
        private const float Pv85ForwardMultiplier = 1.2f;
        private GameObject crew;
        private GameObject obstacle;
        private RaftSeats seats;

        [UnityTest]
        public IEnumerator ForwardAccelerationAndSpeed()
        {
            yield return Load("W1-1");
            var raft = LevelManager.Current.Raft;
            raft.GetComponent<RaftFlowReceiver>().enabled = false;
            var character = GameCatalog.Instance.FindCharacter("Alex");
            var command = Seat(character, raft);
            var tank = crew.GetComponent<GasTank>();
            var origin = raft.Body.position;
            var rotation = raft.Body.rotation;
            float multiplier = raft.Balance.keyboardForwardMultiplier;
            var baseline = new Vector2();
            var pv85 = new Vector2();
            var v11 = new Vector2();
            try
            {
                raft.Balance.keyboardForwardMultiplier = 1f;
                yield return Measure(raft, command, tank, origin, rotation, value => baseline = value);
                raft.Balance.keyboardForwardMultiplier = Pv85ForwardMultiplier;
                yield return Measure(raft, command, tank, origin, rotation, value => pv85 = value);
                raft.Balance.keyboardForwardMultiplier = multiplier;
                yield return Measure(raft, command, tank, origin, rotation, value => v11 = value);
            }
            finally
            {
                raft.Balance.keyboardForwardMultiplier = multiplier;
            }
            Debug.Log($"PV-86 W1-1 Alex W: base {baseline.x:F3} m/s² y {baseline.y:F3} m/s; PV-85 {pv85.x:F3} m/s² y {pv85.y:F3} m/s; " +
                $"v1.1 x{multiplier:F2} {v11.x:F3} m/s² y {v11.y:F3} m/s; tope {raft.Balance.maxWaterSpeed:F1} m/s");
            Assert.That(pv85.y / baseline.y, Is.InRange(1.15f, 1.25f));
            // PV-86: otro 10 a 15 % sobre la velocidad de PV-85 (decisión provisional, pendiente de playtest).
            Assert.That(v11.y / pv85.y, Is.InRange(1.08f, 1.17f));
            Assert.That(v11.x / pv85.x, Is.InRange(1.06f, 1.2f));
            Assert.That(v11.y, Is.LessThanOrEqualTo(raft.Balance.maxWaterSpeed + 0.05f));
        }

        private static IEnumerator Measure(RaftController raft, ScriptedCommandSource command, GasTank tank,
            Vector3 origin, Quaternion rotation, System.Action<Vector2> result)
        {
            var tick = new WaitForFixedUpdate();
            var body = raft.Body;
            command.Command.Swim = Vector2.zero;
            yield return null;
            raft.ResetProtectedMotion();
            body.position = origin;
            body.rotation = rotation;
            raft.transform.SetPositionAndRotation(origin, rotation);
            body.velocity = body.angularVelocity = Vector3.zero;
            tank.SetFraction(1f);
            Physics.SyncTransforms();
            for (int i = 0; i < 30; i++)
                yield return tick;
            var direction = rotation * Vector3.forward;
            command.Command.DriveWithMove = true;
            command.Command.Swim = Vector2.up;
            float firstSpeed = 0f;
            for (int i = 0; i < 15 && firstSpeed < 0.05f; i++)
            {
                yield return tick;
                firstSpeed = Vector3.Dot(body.velocity, direction);
            }
            Assert.That(firstSpeed, Is.GreaterThanOrEqualTo(0.05f));
            float quick = 0f;
            float last = 0f;
            for (int i = 1; i <= 175; i++)
            {
                tank.SetFraction(1f);
                yield return tick;
                last = Vector3.Dot(body.velocity, direction);
                if (i == 25)
                    quick = (last - firstSpeed) / (i * Time.fixedDeltaTime);
            }
            result(new Vector2(quick, last));
        }

        [UnityTest]
        public IEnumerator AllAnimalsAtSpeedAgainstRealBanks([ValueSource(nameof(Levels))] string id)
        {
            yield return Load(id);
            var raft = LevelManager.Current.Raft;
            var flow = Object.FindFirstObjectByType<FlowSpline>();
            Assert.IsTrue(AbilitySceneBoundaryTests.FindBank(flow, raft.Body.position, out var start,
                out var wall, out var outward), id);
            foreach (var animal in GameCatalog.Instance.characters)
                yield return DriveInto(raft, animal, start, outward, wall.point, id + "/" + wall.collider.name, true);
        }

        [UnityTest]
        public IEnumerator AllAnimalsAtSpeedAgainstThinCratesAndRocks()
        {
            yield return Load("W1-1");
            var raft = LevelManager.Current.Raft;
            var start = raft.Body.position;
            var forward = raft.transform.forward;
            var face = start + forward * 4f;
            foreach (var kind in new[] { PrimitiveType.Cube, PrimitiveType.Sphere })
            {
                obstacle = GameObject.CreatePrimitive(kind);
                obstacle.name = kind == PrimitiveType.Cube ? "Caja delgada" : "Roca";
                obstacle.layer = GameLayers.Environment;
                obstacle.transform.SetPositionAndRotation(face + forward * 0.075f, raft.transform.rotation);
                obstacle.transform.localScale = new Vector3(4f, 3f, 0.15f);
                foreach (var animal in GameCatalog.Instance.characters)
                    yield return DriveInto(raft, animal, start, forward, face, obstacle.name, false);
                Object.Destroy(obstacle);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator NormalBlastDoesNotCrossAnOpenWaterEdge(
            [ValueSource(typeof(AbilityBoundaryTests), nameof(AbilityBoundaryTests.Animals))] string animal)
        {
            var rig = new RaftTestRig(new Vector3(0f, 0.3f, -4f));
            var course = ScriptableObject.CreateInstance<LevelData>();
            var flowObject = new GameObject("OpenWaterEdgeCourse", typeof(FlowSpline));
            try
            {
                rig.Water.transform.localScale = new Vector3(12f, 1f, 4f);
                rig.Water.transform.position = Vector3.back * 20f;
                var flow = flowObject.GetComponent<FlowSpline>();
                flow.SetPath(new[] { Vector3.back * 30f, Vector3.zero }, new[] { 0f, 0f }, 20f);
                var raft = rig.Get<RaftController>();
                var command = rig.AddAvatar(180f, animal);
                var tick = new WaitForFixedUpdate();
                yield return tick;
                raft.GetComponent<RaftFlowReceiver>().enabled = false;
                raft.SetChannelBounds(flow, course);
                command.Command.FartHeld = true;
                raft.Body.velocity = Vector3.forward * raft.Balance.maxWaterSpeed;
                for (int i = 0; i < 40; i++)
                {
                    yield return tick;
                    Assert.Less(raft.Body.position.z, 0f, $"{animal} salió por el borde sin pared");
                    Assert.IsTrue(WaterSurface.HasChannelWater(raft.Body.position), animal);
                }
            }
            finally
            {
                rig.Destroy();
                Object.Destroy(course);
                Object.Destroy(flowObject);
            }
        }

        private IEnumerator DriveInto(RaftController raft, CharacterData animal, Vector3 start, Vector3 outward,
            Vector3 surface, string label, bool keyboard)
        {
            var body = raft.Body;
            body.position = start;
            body.rotation = Quaternion.LookRotation(outward);
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            raft.transform.SetPositionAndRotation(body.position, body.rotation);
            raft.GetComponent<RaftChambers>().SetState(15);
            var command = Seat(animal, raft);
            command.Command.DriveWithMove = keyboard;
            command.Command.Swim = keyboard ? Vector2.up : Vector2.zero;
            command.Command.FartHeld = !keyboard;
            Physics.SyncTransforms();
            yield return null;
            body.velocity = outward * raft.Balance.maxWaterSpeed;
            var tick = new WaitForFixedUpdate();
            for (int step = 0; step < 35; step++)
            {
                yield return tick;
                Assert.Less(Vector3.Dot(body.position - surface, outward), -0.1f,
                    $"{label}/{animal.id}, paso {step}, balsa {body.position:F2}");
                Assert.IsTrue(WaterSurface.HasChannelWater(body.position), $"{label}/{animal.id}, salió del río");
            }
            RemoveCrew();
            yield return null;
        }

        private static IEnumerator Load(string id)
        {
            LevelFlow.InGameFlow = false;
            Services.Session.ClearPlayers();
            yield return SceneManager.LoadSceneAsync(GameCatalog.Instance.FindLevel(id).sceneName);
            var level = LevelManager.Current;
            level.SkipIntro();
            float deadline = Time.realtimeSinceStartup + 12f;
            while (level.State != LevelState.Running && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(LevelState.Running, level.State);
        }

        private ScriptedCommandSource Seat(CharacterData character, RaftController raft)
        {
            seats = raft.GetComponent<RaftSeats>();
            crew = Object.Instantiate(character.prefab);
            var source = crew.AddComponent<ScriptedCommandSource>();
            crew.GetComponent<PlayerAvatar>().SetCommandSource(source);
            crew.GetComponent<PlayerSeat>().Sit(seats, 180f);
            return source;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            RemoveCrew();
            Object.Destroy(obstacle);
            yield return SceneManager.LoadSceneAsync(SceneLoader.MENU_SCENE);
        }

        private void RemoveCrew()
        {
            if (crew != null)
            {
                if (seats != null)
                    seats.RemoveCrew(crew.GetComponent<PlayerSeat>());
                Object.Destroy(crew);
            }
            crew = null;
        }
    }
}
