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

        // M9-09: en los recorridos con bots, la tercera caída de W5-5 llegó con el puente ya activo, justo pasado su extremo
        // de bajada (x 632,7) y con la balsa a 8,7 m/s hacia delante y 8,3 m/s de lado. Se cruza el puente centrado y por
        // ambos lados, y se sigue la balsa por el tobogán hasta pasar el final del trigger del abismo.
        [UnityTest]
        public IEnumerator W5_5_HelpBridgeCarriesTheRaftPastTheAbyss()
        {
            yield return Load(W5_5);
            var checkpoints = Object.FindFirstObjectByType<CheckpointSystem>();
            var abyss = Object.FindFirstObjectByType<Abyss>();
            yield return Drop(abyss, checkpoints);
            yield return new WaitForSecondsRealtime(2.1f);
            yield return Drop(abyss, checkpoints);
            Assert.IsTrue(abyss.HelpActive, "El segundo descenso habilita el puente");
            yield return new WaitForSecondsRealtime(2.1f);

            var bridge = System.Array.Find(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None), t => t.name == "PuenteBoyas" &&
                Mathf.Abs(t.position.x - abyss.transform.position.x) < 0.1f && Mathf.Abs(t.position.z - abyss.transform.position.z) < 0.1f);
            Assert.IsNotNull(bridge);
            var water = bridge.Find("Agua");
            float halfLength = water.localScale.z * 0.5f - 3f;
            float halfWidth = water.localScale.x * 0.5f;
            var body = level.Raft.Body;
            int respawns = 0;
            void CountRespawn(RaftController raft) => respawns++;
            checkpoints.RaftRespawned += CountRespawn;
            var failures = new List<string>();
            var trigger = abyss.GetComponent<BoxCollider>();
            var course = Vector3.ProjectOnPlane(bridge.forward, Vector3.up).normalized;
            float triggerEnd = trigger.size.z * 0.5f;
            float triggerTop = trigger.bounds.max.y;
            for (float along = 0f; along <= triggerEnd + 4f; along += 2f)
            {
                var probe = abyss.transform.position + course * along;
                string height = WaterSurface.TryGetHeight(probe, out float y) ? y.ToString("F2") : "sin agua";
                Debug.Log($"M9-09 W5-5 agua a {along:F0} m del centro: {height} (techo del trigger {triggerTop:F2})");
            }
            try
            {
                for (int side = -1; side <= 1; side++)
                {
                    int before = respawns;
                    var start = bridge.position - bridge.forward * (halfLength - 4f) + Vector3.up * 0.6f;
                    body.position = start;
                    body.rotation = bridge.rotation;
                    body.angularVelocity = Vector3.zero;
                    body.velocity = bridge.forward * 8.7f + bridge.right * (side * 8.3f);
                    level.Raft.transform.SetPositionAndRotation(start, bridge.rotation);
                    Physics.SyncTransforms();
                    float maxOffset = 0f;
                    Vector3 last = start;
                    for (int step = 0; step < 300 && respawns == before; step++)
                    {
                        last = body.position;
                        yield return new WaitForFixedUpdate();
                        var local = bridge.InverseTransformPoint(body.position);
                        if (local.z < halfLength)
                            maxOffset = Mathf.Max(maxOffset, Mathf.Abs(local.x));
                        if (Vector3.Dot(body.position - abyss.transform.position, course) > triggerEnd + 4f)
                            break;
                    }
                    float past = Vector3.Dot(last - abyss.transform.position, course);
                    Debug.Log($"M9-09 W5-5 puente lado={side} reapariciones={respawns - before} desvío máximo={maxOffset:F2} de {halfWidth:F2} m, " +
                              $"última posición {last} a {past:F1} m del centro");
                    if (respawns > before)
                    {
                        body.position = last;
                        level.Raft.transform.position = last;
                        yield return Capture("W5-5-puente-caida-lado" + side);
                        failures.Add($"lado {side}: reaparición con el puente activo a {past:F1} m del centro, y={last.y:F2}");
                    }
                    if (level.State != LevelState.Running)
                        break;
                    yield return new WaitForSecondsRealtime(2.1f);
                }
            }
            finally
            {
                checkpoints.RaftRespawned -= CountRespawn;
            }
            Assert.IsEmpty(failures, string.Join(", ", failures));
        }

        // M9-09: recorrido real del último tramo de W5-5 con el puente de ayuda activo. Los bots salen del último checkpoint
        // con el reloj a x1; cualquier reaparición desde el abismo antes de la meta es la caída a corregir.
        [UnityTest, Timeout(120000)]
        public IEnumerator W5_5_BotsFinishOverTheHelpBridge([Values(1, 2, 3)] int seed, [Values(1, 6)] int speed)
        {
            yield return Load(W5_5);
            Random.InitState(seed);
            var checkpoints = Object.FindFirstObjectByType<CheckpointSystem>();
            var abyss = Object.FindFirstObjectByType<Abyss>();
            yield return Drop(abyss, checkpoints);
            yield return new WaitForSecondsRealtime(2.1f);
            yield return Drop(abyss, checkpoints);
            Assert.IsTrue(abyss.HelpActive);
            yield return new WaitForSecondsRealtime(2.1f);

            var last = checkpoints.Active[checkpoints.Active.Count - 1].transform;
            var body = level.Raft.Body;
            var start = last.position + Vector3.up * 0.5f;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = start;
            body.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(last.forward, Vector3.up), Vector3.up);
            level.Raft.transform.SetPositionAndRotation(start, body.rotation);
            Physics.SyncTransforms();
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<BotBrain>().enabled = true;
            Services.TimeController.SetBaseScale(speed);

            var colliders = level.Raft.GetComponentsInChildren<Collider>();
            int falls = abyss.Falls;
            float lowest = float.PositiveInfinity;
            Vector3 lastPosition = body.position;
            var notes = new List<string>();
            float deadline = Time.realtimeSinceStartup + 90f;
            while (level.State == LevelState.Running && Time.realtimeSinceStartup < deadline)
            {
                float bottom = float.PositiveInfinity;
                foreach (var collider in colliders)
                    if (collider.enabled && !collider.isTrigger)
                        bottom = Mathf.Min(bottom, collider.bounds.min.y);
                var position = body.position;
                yield return new WaitForFixedUpdate();
                if (abyss.Falls > falls)
                {
                    falls = abyss.Falls;
                    notes.Add($"caída en {position} con fondo y={bottom:F2}, v={body.velocity}");
                    body.position = position;
                    level.Raft.transform.position = position;
                    yield return Capture($"W5-5-ayuda-caida-{seed}-x{speed}-{notes.Count}");
                }
                lowest = Mathf.Min(lowest, bottom);
                lastPosition = position;
            }
            Services.TimeController.SetBaseScale(1f);
            Debug.Log($"M9-09 W5-5 bots semilla={seed} x{speed} estado={level.State} caídas={notes.Count} fondo mínimo={lowest:F2} " +
                      $"techo del trigger={abyss.GetComponent<BoxCollider>().bounds.max.y:F2} última={lastPosition}");
            foreach (var note in notes)
                Debug.Log("M9-09 W5-5 " + note);
            Assert.IsEmpty(notes, string.Join(", ", notes));
            Assert.AreEqual(LevelState.Finished, level.State, "Los bots llegan a la meta sin reaparecer");
        }

        // M9-09: aterrizaje registrado de la tercera caída de bots_W5-5.csv (t 485,372, puente activo): la balsa toca el
        // extremo bajo del puente a 14 m/s con 17° de cabeceo y 16° de alabeo, resbala bajo el borde del tramo siguiente y su
        // esquina entraba en el trigger del abismo. Se repite con ambos signos de cabeceo y de alabeo.
        [UnityTest]
        public IEnumerator W5_5_RecordedLandingOnTheHelpBridgeDoesNotRespawn([Values(-1, 1)] int pitchSign, [Values(-1, 1)] int rollSign)
        {
            yield return Load(W5_5);
            var checkpoints = Object.FindFirstObjectByType<CheckpointSystem>();
            var abyss = Object.FindFirstObjectByType<Abyss>();
            yield return Drop(abyss, checkpoints);
            yield return new WaitForSecondsRealtime(2.1f);
            yield return Drop(abyss, checkpoints);
            Assert.IsTrue(abyss.HelpActive);
            yield return new WaitForSecondsRealtime(2.1f);

            var body = level.Raft.Body;
            var colliders = level.Raft.GetComponentsInChildren<Collider>();
            var start = new Vector3(625.39f, -43.216f, 205.69f);
            var rotation = Quaternion.Euler(17f * pitchSign, 90f, 16.3f * rollSign);
            body.position = start;
            body.rotation = rotation;
            body.angularVelocity = Vector3.zero;
            body.velocity = new Vector3(11.28f, -9.91f, -3.17f);
            level.Raft.transform.SetPositionAndRotation(start, rotation);
            Physics.SyncTransforms();
            int falls = abyss.Falls;
            float lowest = float.PositiveInfinity;
            Vector3 before = start;
            for (int step = 0; step < 150 && abyss.Falls == falls && level.State == LevelState.Running; step++)
            {
                before = body.position;
                foreach (var collider in colliders)
                    if (collider.enabled && !collider.isTrigger)
                        lowest = Mathf.Min(lowest, collider.bounds.min.y);
                yield return new WaitForFixedUpdate();
            }
            float top = abyss.GetComponent<BoxCollider>().bounds.max.y;
            bool fell = abyss.Falls > falls;
            Debug.Log($"M9-09 W5-5 aterrizaje cabeceo={pitchSign} alabeo={rollSign} caída={fell} fondo mínimo={lowest:F2} " +
                      $"techo del trigger={top:F2} última={before}");
            if (fell)
            {
                body.position = before;
                level.Raft.transform.position = before;
                yield return Capture($"W5-5-aterrizaje-caida-{pitchSign}-{rollSign}");
            }
            Assert.IsFalse(fell, $"La balsa reapareció desde el abismo con el puente activo (fondo {lowest:F2}, techo {top:F2})");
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
