#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GasSafari.Bots;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.Progression;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // M9-09: clipping fuera de los recorridos que ensayan los bots. En los cinco niveles con más peligros (menú Gas Safari / QA /
    // Contar peligros por nivel) se lanza la balsa cada 30 m del cauce por los dos carriles exteriores, al 75 % del medio
    // ancho, a 8 y 18 m/s y con los bots apagados. Falla si el detector de cruces encuentra un sólido atravesado o si la balsa
    // queda más de 0,25 m dentro de un sólido durante tres pasos de física seguidos. Un roce de un solo paso a 18 m/s es normal.
    // Umbrales: decisión provisional, pendiente de playtest.
    public class OffRouteClippingChecks
    {
        public static readonly string[] Levels =
        {
            "N10_W2-5_ArrecifeJefe", "N06_W2-1_CajasDeriva", "N30_W6-5_CoronaRey", "N19_W4-4_RioSubterraneo", "N26_W6-1_FiestaEspejo"
        };

        private const float Spacing = 30f;
        private const float MaxPenetration = 0.25f;
        private const int StuckSteps = 3;
        private const int StepsPerLaunch = 50;
        private const float TestSpeed = 3f;
        private static readonly float[] Lanes = { -0.75f, 0.75f };
        private static readonly float[] Speeds = { 8f, 18f };
        private static readonly string[] Crew = { "Alex", "Marty", "Melman", "Gloria" };
        private readonly Collider[] overlaps = new Collider[32];

        private Scene loaded;
        private LevelManager level;

        [UnityTest]
        public IEnumerator W6_1_HarborGateLeavesRoomForTheCrew()
        {
            yield return Load("N26_W6-1_FiestaEspejo");
            var gate = loaded.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TimedGate>())
                .Single(item => Mathf.Abs(item.transform.position.z - 100f) < 2f);
            var guard = gate.GetComponentsInChildren<BoxCollider>(true).SingleOrDefault(item => item.name == "DefensaCompuerta");
            Assert.IsNotNull(guard);
            var body = level.Raft.Body;
            var forward = gate.transform.forward;
            Vector3 crossing = gate.transform.position + Vector3.up * 0.65f;
            float end = Time.time + gate.Cycle * 2f;
            while ((gate.IsClosed || guard.enabled) && Time.time < end)
                yield return new WaitForFixedUpdate();
            Assert.IsFalse(guard.enabled, "la defensa sube por completo");

            body.isKinematic = true;
            Place(level.Raft, body, crossing, Quaternion.LookRotation(forward));
            end = Time.time + gate.Cycle;
            while (Time.time < end)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(guard.enabled, "la hoja bajó sobre la tripulación que estaba cruzando");
            }
            ClippingEvidence.View("W6-1-compuerta-abierta", crossing + Vector3.up, forward * -7f + gate.transform.right * 4f + Vector3.up * 4f, Camera.main);

            Place(level.Raft, body, crossing - forward * 6f, Quaternion.LookRotation(forward));
            end = Time.time + gate.Cycle * 2f;
            while (!guard.enabled && Time.time < end)
                yield return new WaitForFixedUpdate();
            Assert.IsTrue(guard.enabled, "la compuerta debe volver a cerrar con el paso libre");
            body.isKinematic = false;
            body.velocity = forward * 12f;
            yield return new WaitForSeconds(0.42f);
            ClippingEvidence.View("W6-1-compuerta-contacto", crossing + Vector3.up, forward * -8f + gate.transform.right * 4f + Vector3.up * 5f, Camera.main);
        }

        [UnityTest]
        public IEnumerator W6_5_HarborWallKeepsSeatedCapsulesOutside()
        {
            yield return Load("N30_W6-5_CoronaRey");
            var colliders = loaded.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BoxCollider>()).ToArray();
            Assert.IsTrue(colliders.Any(collider => collider.name == "DefensaPuertoOeste"));
            var walls = colliders.Where(collider => collider.name == "Wall" && collider.transform.position.x < 0f &&
                Mathf.Abs(collider.transform.position.z - 97f) < 12f).ToArray();
            Assert.IsNotEmpty(walls);
            var crewCapsules = level.Avatars.Select(avatar => avatar.GetComponent<CapsuleCollider>()).ToArray();
            var raft = level.Raft;
            var body = raft.Body;
            Vector3 start = new Vector3(-2f, 0.65f, 97f);
            Place(raft, body, start, Quaternion.identity);
            body.velocity = Vector3.left * 18f;
            body.angularVelocity = Vector3.zero;
            float deepest = 0f;
            Vector3 point = body.position;
            float end = Time.time + 0.85f;
            while (Time.time < end)
            {
                yield return new WaitForFixedUpdate();
                foreach (var capsule in crewCapsules)
                foreach (var wall in walls)
                {
                    if (Physics.ComputePenetration(capsule, capsule.transform.position, capsule.transform.rotation,
                        wall, wall.transform.position, wall.transform.rotation, out _, out float depth) && depth > deepest)
                    {
                        deepest = depth;
                        point = body.position;
                    }
                }
            }
            ClippingEvidence.View("W6-5-pared-puerto", new Vector3(-4.5f, 0.6f, 97f), new Vector3(3f, 5f, -6f), Camera.main);
            Debug.Log($"M9-09 pared oeste W6-5: máximo {deepest:F2} m en {point:F2}");
            Assert.Less(deepest, 0.18f, "penetración de una cápsula de la tripulación contra la pared original");

            Place(raft, body, start, Quaternion.identity);
            foreach (var avatar in level.Avatars)
                if (!avatar.GetComponent<Raft.PlayerSeat>().IsSeated)
                    avatar.GetComponent<AvatarFall>().ReturnToRaft();
            body.velocity = Vector3.left * 5f;
            body.angularVelocity = Vector3.zero;
            end = Time.time + 2f;
            while (body.velocity.x < -0.05f && Time.time < end)
                yield return new WaitForFixedUpdate();
            ClippingEvidence.View("W6-5-pared-tripulacion", body.position + Vector3.up, new Vector3(3f, 3f, -5f), Camera.main);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator RaftDoesNotClipOffTheRehearsedLine([ValueSource(nameof(Levels))] string scene)
        {
            yield return Load(scene);
            var spline = Object.FindFirstObjectByType<FlowSpline>();
            Assert.IsNotNull(spline, "El nivel no tiene cauce");
            var raft = level.Raft;
            var body = raft.Body;
            var probe = raft.gameObject.AddComponent<RaftCollisionProbe>();
            probe.Bind(level, "fuera-" + scene);
            var colliders = raft.GetComponentsInChildren<Collider>();
            int solidMask = (1 << GameLayers.Environment) | (1 << GameLayers.Hazard);
            var problems = new List<string>();
            int hint = 0;
            int launches = 0;
            int narrowed = 0;
            int skipped = 0;
            float worst = 0f;
            string worstAt = "-";
            Services.TimeController.SetBaseScale(TestSpeed);

            var station = spline.GetPointAhead(body.position, ref hint, 0f);
            while (spline.GetProgress(station, ref hint) < 0.97f && level.State != LevelState.Finished)
            {
                var next = spline.GetPointAhead(station, ref hint, Spacing);
                if ((next - station).sqrMagnitude < 1f)
                    break;
                station = next;
                var forward = Vector3.ProjectOnPlane(spline.GetDirectionAhead(station, ref hint, 0f), Vector3.up).normalized;
                if (forward.sqrMagnitude < 0.5f)
                    continue;
                foreach (float lane in Lanes)
                    foreach (float speed in Speeds)
                    {
                        if (level.State == LevelState.Finished)
                            break;
                        if (level.State != LevelState.Running)
                            yield return WaitRunning();

                        // Donde el cauce se estrecha, el carril exterior puede quedar dentro de la orilla: se acerca al centro. Si
                        // el centro también está ocupado (una compuerta cerrada justo en la estación), se adelanta hasta 12 m.
                        float wanted = lane * spline.Width * 0.5f;
                        if (!FindClearStart(raft, body, colliders, solidMask, spline, station, wanted, ref hint, out float offset))
                        {
                            skipped++;
                            continue;
                        }
                        if (Mathf.Abs(offset) < Mathf.Abs(wanted) - 0.01f)
                            narrowed++;
                        body.velocity = forward * speed;
                        body.angularVelocity = Vector3.zero;
                        launches++;

                        int inside = 0;
                        for (int step = 0; step < StepsPerLaunch && level.State == LevelState.Running; step++)
                        {
                            yield return new WaitForFixedUpdate();
                            float depth = Penetration(colliders, body, solidMask, out var other, out var part);
                            if (depth > worst)
                            {
                                worst = depth;
                                worstAt = $"{part.name}/{other.name} en {body.position:F1}";
                            }
                            inside = depth > MaxPenetration ? inside + 1 : 0;
                            if (inside >= StuckSteps)
                            {
                                problems.Add($"{part.name}/{other.name} {depth:F2} m en {body.position:F1} a {body.velocity.magnitude:F1} m/s " +
                                             $"(carril {lane:+0.00;-0.00}, lanzada a {speed} m/s)");
                                probe.Capture("penetracion-" + problems.Count);
                                break;
                            }
                        }
                    }
            }

            Services.TimeController.SetBaseScale(1f);
            Debug.Log($"M9-09 fuera de ruta {scene}: lanzamientos={launches} (carril acercado al centro en {narrowed}, " +
                      $"omitidos por salida ocupada {skipped}) " +
                      $"cruces={probe.Crossings} penetración máxima={worst:F2} m ({worstAt}) problemas={problems.Count}");
            foreach (var problem in problems)
                Debug.Log($"M9-09 fuera de ruta {scene}: {problem}");
            Assert.Greater(launches, 0);
            Assert.AreEqual(0, probe.Crossings, "Cruces a través de sólidos");
            Assert.IsEmpty(problems, string.Join(", ", problems));
        }

        private static void Place(Component raft, Rigidbody body, Vector3 position, Quaternion rotation)
        {
            body.position = position;
            body.rotation = rotation;
            raft.transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
        }

        private bool FindClearStart(Component raft, Rigidbody body, Collider[] colliders, int mask, FlowSpline spline,
            Vector3 station, float wanted, ref int hint, out float offset)
        {
            var rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(spline.GetDirectionAhead(station, ref hint, 0f), Vector3.up), Vector3.up);
            var right = rotation * Vector3.right;
            for (float ahead = 0f; ahead <= 12f; ahead += 3f)
            {
                var point = ahead > 0f ? spline.GetPointAhead(station, ref hint, ahead) : station;
                for (offset = wanted; ; offset -= Mathf.Sign(offset) * 0.5f)
                {
                    Place(raft, body, point + right * offset + Vector3.up * 0.6f, rotation);
                    if (Penetration(colliders, body, mask, out _, out _) <= 0.05f)
                        return true;
                    if (Mathf.Abs(offset) <= 0.5f)
                        break;
                }
            }
            offset = 0f;
            return false;
        }

        // Profundidad máxima de los colliders sólidos del cuerpo de la balsa (no los avatares sentados) dentro de entorno y
        // peligros, solo entre capas que chocan.
        private float Penetration(Collider[] colliders, Rigidbody body, int mask, out Collider deepest, out Collider part)
        {
            float worst = 0f;
            deepest = null;
            part = null;
            foreach (var own in colliders)
            {
                if (own == null || !own.enabled || own.isTrigger || own.attachedRigidbody != body || own is MeshCollider { convex: false })
                    continue;
                var bounds = own.bounds;
                int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents, overlaps, Quaternion.identity, mask,
                    QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var other = overlaps[i];
                    if (other.attachedRigidbody == body || Physics.GetIgnoreLayerCollision(own.gameObject.layer, other.gameObject.layer))
                        continue;
                    var ownTransform = own.transform;
                    var otherTransform = other.transform;
                    if (Physics.ComputePenetration(own, ownTransform.position, ownTransform.rotation,
                            other, otherTransform.position, otherTransform.rotation, out _, out float distance) && distance > worst)
                    {
                        worst = distance;
                        deepest = other;
                        part = own;
                    }
                }
            }
            return worst;
        }

        private IEnumerator WaitRunning()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (level.State != LevelState.Running && level.State != LevelState.Finished && Time.realtimeSinceStartup < deadline)
                yield return null;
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
            Directory.CreateDirectory(RaftCollisionProbe.Folder);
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

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Services.TimeController.SetBaseScale(1f);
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
