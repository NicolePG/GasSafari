using System.Collections;
using GasSafari.Abilities;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Team;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public class AbilitySceneBoundaryTests
    {
        public static readonly string[] Levels = { "W1-1", "W1-2", "W2-1", "W3-3", "W4-1", "W5-4", "W6-5" };
        public static readonly bool[] CityLaunches = { false, true };
        private GameObject avatarObject;
        private GameObject anchorObject;
        private RaftSeats seats;

        [UnityTest]
        public IEnumerator CitySidewalk_StopsRaftAboveTheWall([ValueSource(nameof(CityLaunches))] bool useSuper)
        {
            Services.Session.ClearPlayers();
            var data = GameCatalog.Instance.FindLevel("W1-3");
            yield return SceneManager.LoadSceneAsync(data.sceneName);
            var level = LevelManager.Current;
            level.SkipIntro();
            float deadline = Time.realtimeSinceStartup + 15f;
            while (level.State != LevelState.Running && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(LevelState.Running, level.State);

            var raft = level.Raft;
            seats = raft.GetComponent<RaftSeats>();
            var body = raft.Body;
            var direction = useSuper ? Vector3.right : Vector3.left;
            body.position = Vector3.up * 3.6f + Vector3.forward * 78f + direction * 3.5f;
            body.rotation = Quaternion.LookRotation(direction);
            raft.transform.SetPositionAndRotation(body.position, body.rotation);
            Physics.SyncTransforms();
            Assert.IsTrue(HasWater(Vector3.forward * 78f + direction * 10f, out _),
                "el plano visual también pasa por debajo de la acera");

            if (useSuper)
            {
                avatarObject = Object.Instantiate(GameCatalog.Instance.FindCharacter("Gloria").prefab);
                var source = avatarObject.AddComponent<ScriptedCommandSource>();
                avatarObject.GetComponent<PlayerAvatar>().SetCommandSource(source);
                avatarObject.GetComponent<PlayerSeat>().Sit(seats, 180f);
                var meter = raft.GetComponent<TeamMeter>();
                meter.Set(meter.Max);
                source.Command.SuperHeld = true;
                yield return null;
                Assert.IsFalse(meter.IsFull, "se lanzó el Súper Pedo");
            }
            else
            {
                body.velocity = direction * raft.Balance.maxWaterSpeed + Vector3.up * 2f;
            }

            for (int step = 0; step < 55; step++)
            {
                yield return new WaitForFixedUpdate();
                Assert.Less(Mathf.Abs(body.position.x) + raft.Radius, 8.05f,
                    $"W1-3, Súper Pedo={useSuper}, paso={step}, casco={body.position:F2}");
            }
        }

        [UnityTest]
        public IEnumerator EachAbilityNearASolidBank([ValueSource(nameof(Levels))] string levelId)
        {
            Services.Session.ClearPlayers();
            var catalog = GameCatalog.Instance;
            var data = catalog.FindLevel(levelId);
            Assert.IsNotNull(data);
            yield return SceneManager.LoadSceneAsync(data.sceneName);
            var level = LevelManager.Current;
            Assert.IsNotNull(level);
            level.SkipIntro();
            float deadline = Time.realtimeSinceStartup + 15f;
            while (level.State != LevelState.Running && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(LevelState.Running, level.State);
            var raft = level.Raft;
            seats = raft.GetComponent<RaftSeats>();
            var body = raft.Body;
            var flow = Object.FindFirstObjectByType<FlowSpline>();
            Assert.IsNotNull(flow);
            Assert.IsTrue(FindBank(flow, body.position, out var start, out var wall, out var outward), levelId);
            Debug.Log($"PV-82 {levelId}: {wall.collider.name}, capa {LayerMask.LayerToName(wall.collider.gameObject.layer)}, impacto {wall.point:F2}");

            foreach (var character in catalog.characters)
            {
                if (character == null || character.ability == null)
                    continue;

                var forward = character.ability is RoarAbility ? -outward : outward;
                body.position = start;
                body.rotation = Quaternion.LookRotation(forward);
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                raft.transform.SetPositionAndRotation(body.position, body.rotation);
                Physics.SyncTransforms();

                avatarObject = Object.Instantiate(character.prefab);
                var avatar = avatarObject.GetComponent<PlayerAvatar>();
                var source = avatarObject.AddComponent<ScriptedCommandSource>();
                avatar.SetCommandSource(source);
                avatarObject.GetComponent<PlayerSeat>().Sit(seats, 180f);
                if (character.ability is NeckHookAbility)
                {
                    anchorObject = new GameObject("TestAnchor", typeof(Anchor));
                    anchorObject.transform.position = start - outward + Vector3.Cross(Vector3.up, outward) * 3f;
                }
                yield return new WaitForFixedUpdate();
                body.velocity = outward * raft.Balance.maxWaterSpeed;
                source.Command.AbilityHeld = true;
                source.Command.AbilityPresses++;
                yield return null;
                Assert.IsFalse(avatarObject.GetComponent<AbilityRunner>().Cooldown.IsReady, character.id);

                for (int i = 0; i < 36; i++)
                {
                    yield return new WaitForFixedUpdate();
                    var point = body.position;
                    Assert.Less(Vector3.Dot(point - wall.point, outward), 0f,
                        $"{levelId}/{character.id}, atravesó {wall.collider.name}, centro {point:F2}");
                    Assert.IsTrue(HasWater(point, out _), $"{levelId}/{character.id}, centro fuera del agua {point:F2}");
                }
                RemoveCrew();
                yield return null;
            }
        }

        private void RemoveCrew()
        {
            if (avatarObject != null && seats != null)
                seats.RemoveCrew(avatarObject.GetComponent<PlayerSeat>());
            Object.Destroy(avatarObject);
            Object.Destroy(anchorObject);
        }

        internal static bool FindBank(FlowSpline flow, Vector3 from, out Vector3 start, out RaycastHit wall, out Vector3 outward)
        {
            int hint = 0;
            int mask = (1 << GameLayers.Environment) | (1 << GameLayers.Hazard);
            for (float distance = 12f; distance < flow.Length * 0.8f; distance += 12f)
            {
                var center = flow.GetPointAhead(from, ref hint, distance);
                if (!HasWater(center, out var water))
                    continue;
                center.y = water + 0.6f;
                var tangent = flow.GetDirectionAhead(center, ref hint, 0f);
                var right = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int side = -1; side <= 1; side += 2)
                {
                    outward = right * side;
                    if (!Physics.Raycast(center, outward, out wall, flow.Width + 6f, mask, QueryTriggerInteraction.Ignore) ||
                        wall.distance < 4.1f || Vector3.Dot(wall.normal, outward) > -0.7f ||
                        !wall.collider.name.Contains("Wall"))
                        continue;
                    start = wall.point - outward * 4f;
                    if (HasWater(start, out _))
                        return true;
                }
            }
            start = default;
            wall = default;
            outward = default;
            return false;
        }

        private static bool HasWater(Vector3 at, out float height)
        {
            bool hit = Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit water, 11f,
                GameLayers.WaterMask, QueryTriggerInteraction.Collide);
            height = water.point.y;
            return hit;
        }

        [UnityTearDown]
        public IEnumerator ReturnToMenu()
        {
            RemoveCrew();
            yield return SceneManager.LoadSceneAsync(UI.SceneLoader.MENU_SCENE);
        }
    }
}
