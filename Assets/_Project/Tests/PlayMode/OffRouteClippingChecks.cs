#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using GasSafari.Bots;
using GasSafari.Core;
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
