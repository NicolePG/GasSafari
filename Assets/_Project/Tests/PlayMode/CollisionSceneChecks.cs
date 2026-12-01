#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using GasSafari.Bots;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public class CollisionSceneChecks
    {
        private const string W3_2 = "N12_W3-2_RioLianas";
        private const string W5_5 = "N25_W5-5_MegatoboganJefe";
        private const string W6_5 = "N30_W6-5_CoronaRey";
        private static readonly string[] Crew = { "Alex", "Marty", "Melman", "Gloria" };

        private Scene loaded;
        private LevelManager level;

        [UnityTest]
        public IEnumerator W3_2_CentreLaneClearsLastLogAtItsWidestAngle()
        {
            yield return Load(W3_2);
            var log = System.Array.Find(Object.FindObjectsByType<SpinningLog>(FindObjectsSortMode.None), x => x.name == "Tronco_3");
            Assert.IsNotNull(log);
            log.enabled = false;
            log.GetComponent<Rigidbody>().rotation = Quaternion.identity;
            log.transform.rotation = Quaternion.identity;

            var raft = level.Raft;
            var body = raft.Body;
            var at = new Vector3(0f, 0.5f, log.transform.position.z - 4f);
            body.isKinematic = true;
            body.position = at;
            body.rotation = Quaternion.identity;
            raft.transform.SetPositionAndRotation(at, Quaternion.identity);
            Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.4f);

            var telemetry = raft.gameObject.AddComponent<RaftTelemetry>();
            body.isKinematic = false;
            body.velocity = Vector3.forward * 10f;
            float end = log.transform.position.z + 3f;
            bool hit = false;
            for (int step = 0; step < 100 && body.position.z < end && !hit; step++)
            {
                yield return new WaitForFixedUpdate();
                foreach (var contact in telemetry.Contacts)
                    hit |= contact.Other == log.name;
            }

            bool passed = !hit && body.position.z >= end;
            yield return Capture(passed ? "W3-2-tronco-paso" : "W3-2-tronco-contacto");
            Assert.IsFalse(hit, "La balsa centrada golpeó Tronco_3 de frente");
            Assert.GreaterOrEqual(body.position.z, end, "La balsa sale por el otro lado del tronco");
        }

        [UnityTest]
        public IEnumerator SceneAbyssesReturnTheRaftToItsCheckpoint(
            [Values("N18_W4-3_GeiseresVapor", "N22_W5-2_RampasAbismo", W5_5, W6_5)] string scene)
        {
            yield return Load(scene);
            var checkpoints = Object.FindFirstObjectByType<CheckpointSystem>();
            var abysses = Object.FindObjectsByType<Abyss>(FindObjectsSortMode.None);
            Assert.IsNotEmpty(abysses);
            var problems = new List<string>();
            for (int i = 0; i < abysses.Length; i++)
            {
                var abyss = abysses[i];
                int before = abyss.Falls;
                yield return Drop(abyss, checkpoints);
                if (abyss.Falls <= before || !returned)
                {
                    yield return Capture(scene + "-abismo-" + i);
                    problems.Add($"{scene} abismo {i} no registró la caída y la reaparición");
                }
                yield return new WaitForSecondsRealtime(2.1f);
            }
            Debug.Log($"M9-09 {scene} abismos probados={abysses.Length}, fallos={problems.Count}");
            Assert.IsEmpty(problems, string.Join(", ", problems));
        }

        [UnityTest]
        public IEnumerator BuoyBridgeSupportsBothSidesAfterTwoFalls([Values(W5_5, W6_5)] string scene)
        {
            yield return Load(scene);
            var checkpoints = Object.FindFirstObjectByType<CheckpointSystem>();
            var abysses = Object.FindObjectsByType<Abyss>(FindObjectsSortMode.None);
            Assert.IsNotEmpty(abysses);
            var transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < abysses.Length; i++)
            {
                var abyss = abysses[i];
                Assert.IsFalse(abyss.HelpActive);
                yield return Drop(abyss, checkpoints);
                Assert.IsTrue(returned);
                yield return new WaitForSecondsRealtime(2.1f);
                yield return Drop(abyss, checkpoints);
                Assert.IsTrue(returned);
                Assert.IsTrue(abyss.HelpActive, "El segundo descenso habilita el puente");

                var bridge = System.Array.Find(transforms, t => t.name == "PuenteBoyas" &&
                    Mathf.Abs(t.position.x - abyss.transform.position.x) < 0.1f &&
                    Mathf.Abs(t.position.z - abyss.transform.position.z) < 0.1f);
                Assert.IsNotNull(bridge);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 point = bridge.position + bridge.right * (side * 5f);
                    bool supported = WaterSurface.TryGetHeight(point, out _);
                    if (!supported)
                    {
                        level.Raft.Body.position = point + Vector3.up;
                        yield return Capture(scene + "-lado-sin-apoyo-" + i + "-" + side);
                    }
                    Assert.IsTrue(supported, $"El puente deja agua transitable a 5 m del centro (lado {side})");
                }
            }
        }

        private bool returned;

        private IEnumerator Drop(Abyss abyss, CheckpointSystem checkpoints)
        {
            int index = checkpoints.CurrentIndex;
            Vector3 expected = checkpoints.Current.transform.position;
            returned = false;
            void OnReturn(RaftController raft)
            {
                returned = raft == level.Raft && checkpoints.CurrentIndex == index &&
                    (raft.Body.position - expected).sqrMagnitude < 9f;
            }
            checkpoints.RaftRespawned += OnReturn;
            var bounds = abyss.GetComponent<BoxCollider>().bounds;
            var start = new Vector3(bounds.center.x, bounds.max.y + 1f, bounds.center.z);
            var body = level.Raft.Body;
            body.position = start;
            body.rotation = Quaternion.identity;
            body.angularVelocity = Vector3.zero;
            body.velocity = Vector3.down * 8f;
            level.Raft.transform.SetPositionAndRotation(start, Quaternion.identity);
            Physics.SyncTransforms();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!returned && Time.realtimeSinceStartup < deadline)
                yield return null;
            checkpoints.RaftRespawned -= OnReturn;
        }

        private IEnumerator Load(string scene)
        {
            var catalog = GameCatalog.Instance;
            Services.Session.ClearPlayers();
            Services.Session.Difficulty = catalog.FindDifficulty("Normal");
            for (int i = 0; i < Crew.Length; i++)
            {
                Services.Session.AddPlayer(new PlayerSlot(i, catalog.playerPalette.Get(i), null, null)
                {
                    IsBot = true,
                    Character = catalog.FindCharacter(Crew[i])
                });
            }
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                $"Assets/_Project/Scenes/Juego/Niveles/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            loaded = SceneManager.GetSceneByName(scene);
            SceneManager.SetActiveScene(loaded);
            level = LevelManager.Current;
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<BotBrain>().enabled = false;
            level.SkipIntro();
            float deadline = Time.realtimeSinceStartup + 15f;
            while (level.State != LevelState.Running && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(LevelState.Running, level.State);
        }

        private static IEnumerator Capture(string name)
        {
            Directory.CreateDirectory(RaftCollisionProbe.Folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(RaftCollisionProbe.Folder, name + ".png"));
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            if (level != null)
            {
                foreach (var avatar in level.Avatars)
                    Object.Destroy(avatar.gameObject);
                if (level.Raft != null)
                    Object.Destroy(level.Raft.gameObject);
            }
            if (loaded.IsValid() && loaded.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loaded);
            Services.Session.ClearPlayers();
        }
    }
}
#endif
