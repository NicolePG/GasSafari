using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Modes;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // M7-11 + M7-12: Carrera por Equipos local con 4 bots (2 por balsa) en pistas de 3 mundos. Las dos balsas salen de sus
    // TeamRaceSpawn, cada mitad de la pantalla sigue a la suya, la primera en la meta gana (sin contar como nivel terminado)
    // y el panel de la serie ofrece la pista siguiente. Tiempo de juego x3; límite Plata x1.3 de cada pista.
    public class TeamRaceBotTests
    {
        private static readonly string[] Crew = { "Alex", "Marty", "Melman", "Gloria" };

        private string savePath;
        private string sceneName;
        private TeamRaceMode mode;
        private int levelFinishedEvents;
        private int globalRespawns;

        [UnityTest, Timeout(600000)]
        public IEnumerator W1_3_TwoBotRafts_RaceToTheFinish()
        {
            yield return Race("N03_W1-3_RioCiudad", "W1-3", 360f * 1.3f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator W2_2_TwoBotRafts_RaceToTheFinish()
        {
            yield return Race("N07_W2-2_Tormenta", "W2-2", 295f * 1.3f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator W4_1_TwoBotRafts_RaceToTheFinish()
        {
            yield return Race("N16_W4-1_CascadasEscalonadas", "W4-1", 240f * 1.3f);
        }

        // Una balsa que se hunde reaparece sola en su salida; la otra sigue corriendo y el nivel no entra en reaparición.
        [UnityTest, Timeout(180000)]
        public IEnumerator SinkingOneRaft_RespawnsOnlyThatRaft_AtItsLane()
        {
            yield return Load("N03_W1-3_RioCiudad", "W1-3");
            var level = LevelManager.Current;
            yield return WaitForRunning(level);
            yield return new WaitForSeconds(4f);
            var blue = mode.Rafts[TeamRaceMode.BLUE];
            var orange = mode.Rafts[TeamRaceMode.ORANGE];
            var blueBefore = blue.transform.position;
            var orangeSpawn = TeamRaceSpawn.FindAll()[TeamRaceMode.ORANGE];
            var problems = new List<string>();
            if (Vector3.Distance(orange.transform.position, orangeSpawn.Position) < 3f)
                problems.Add("la balsa Naranja no avanzó en 4 s");

            Vector3? respawnedAt = null;
            System.Action<RaftController> onRespawned = r => { if (r == orange) respawnedAt = r.transform.position; };
            mode.Checkpoints.RaftRespawned += onRespawned;
            GameEvents.RaiseRaftSunk(orange);
            yield return null;
            if (!mode.Checkpoints.IsRaftRespawning(orange))
                problems.Add("la Naranja no empezó a reaparecer");
            if (mode.Checkpoints.IsRespawning)
                problems.Add("la balsa Azul también reaparece");
            yield return new WaitForSeconds(2.5f);
            mode.Checkpoints.RaftRespawned -= onRespawned;
            if (respawnedAt == null)
                problems.Add("la Naranja no reapareció");
            else if (Vector3.Distance(respawnedAt.Value, orangeSpawn.Position) > 0.5f)
                problems.Add($"la Naranja reaparece lejos de su salida ({Vector3.Distance(respawnedAt.Value, orangeSpawn.Position):F1} m)");
            if (Vector3.Distance(blue.transform.position, blueBefore) < 1f)
                problems.Add("la Azul se quedó quieta");
            if ((blue.transform.position - orangeSpawn.Position).sqrMagnitude < 1f)
                problems.Add("la Azul fue llevada a la salida Naranja");
            if (level.State != LevelState.Running)
                problems.Add("el nivel salió de Running: " + level.State);
            if (globalRespawns != 0)
                problems.Add("la reaparición de la Naranja reinició los peligros del nivel (OnRespawn global)");
            if (mode.Checkpoints.IndexOf(orange) != 0)
                problems.Add("la Naranja tiene checkpoint " + mode.Checkpoints.IndexOf(orange));
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        // ---------------------------------------------------------------- carrera completa
        private IEnumerator Race(string scene, string id, float limit)
        {
            yield return Load(scene, id);
            var level = LevelManager.Current;
            var problems = new List<string>();
            CheckStart(id, problems);
            yield return WaitForRunning(level);
            yield return new WaitForSeconds(0.5f);
            CheckCameras(id, problems);

            float elapsed = 0f;
            float realStart = Time.realtimeSinceStartup;
            int respawns = 0;
            System.Action<RaftController> onRespawn = r => respawns++;
            mode.Checkpoints.RaftRespawned += onRespawn;
            while (mode.Winner < 0 && elapsed < limit)
            {
                yield return new WaitForSeconds(1f);
                elapsed += 1f;
                if (((int)elapsed) % 20 == 0)
                    Debug.Log($"TEAMRACE {id} t={elapsed:F0}s real={Time.realtimeSinceStartup - realStart:F0}s azul={mode.Distance(0):F0}m naranja={mode.Distance(1):F0}m de {mode.CourseLength:F0} reapariciones={respawns}");
            }
            mode.Checkpoints.RaftRespawned -= onRespawn;
            int loser = 1 - mode.Winner;
            Debug.Log($"TEAMRACE {id} ganador={mode.Winner} tiempo={mode.WinnerTime:F1}s azul={mode.Distance(0):F0}m naranja={mode.Distance(1):F0}m de {mode.CourseLength:F0} reapariciones={respawns} real={Time.realtimeSinceStartup - realStart:F0}s");

            if (mode.Winner < 0)
                problems.Add($"{id}: ninguna balsa llegó a la meta en {limit:F0} s");
            else
            {
                if (TeamRaceSeries.Wins(mode.Winner) != 1 || TeamRaceSeries.Wins(loser) != 0)
                    problems.Add($"{id}: la serie no anotó la victoria ({TeamRaceSeries.Wins(0)}-{TeamRaceSeries.Wins(1)})");
                if (mode.Distance(loser) < mode.CourseLength * 0.25f)
                    problems.Add($"{id}: la balsa perdedora casi no avanzó ({mode.Distance(loser):F0} m de {mode.CourseLength:F0})");
                float wait = 0f;
                while (level.State != LevelState.Results && wait < 6f)
                {
                    wait += Time.deltaTime;
                    yield return null;
                }
                yield return null;
                if (mode.Hud == null || !mode.Hud.ResultsPanel.activeSelf)
                    problems.Add($"{id}: no aparece el panel de la serie");
                else if (!mode.Hud.NextButton.gameObject.activeSelf)
                    problems.Add($"{id}: con 1-0 falta \"Siguiente pista\"");
                var levelResults = Object.FindFirstObjectByType<ResultsController>();
                if (levelResults != null && levelResults.Results != null)
                    problems.Add($"{id}: se armaron los resultados del nivel (estrellas)");
            }
            if (levelFinishedEvents != 0)
                problems.Add($"{id}: la carrera contó como nivel terminado");
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        private void CheckStart(string id, List<string> problems)
        {
            var spawns = TeamRaceSpawn.FindAll();
            if (spawns[0] == null || spawns[1] == null)
            {
                problems.Add($"{id}: faltan las TeamRaceSpawn");
                return;
            }
            for (int team = 0; team < 2; team++)
            {
                var raft = mode.Rafts[team];
                if (raft == null)
                {
                    problems.Add($"{id}: falta la balsa {team}");
                    continue;
                }
                if (Vector3.Distance(raft.transform.position, spawns[team].Position) > 1f)
                    problems.Add($"{id}: la balsa {team} no sale de su TeamRaceSpawn");
                int crew = raft.GetComponent<RaftSeats>().Crew.Count;
                if (crew != 2)
                    problems.Add($"{id}: la balsa {team} lleva {crew} animales");
            }
            if (mode.Rafts[0] != LevelManager.Current.Raft)
                problems.Add($"{id}: la Azul no es la balsa del nivel");
        }

        // Cada mitad de la pantalla: su cámara, su cámara virtual activa y su balsa en el encuadre.
        private void CheckCameras(string id, List<string> problems)
        {
            var split = mode.Split;
            if (split == null || !split.IsSplit || split.LeftCamera == null)
            {
                problems.Add($"{id}: no hay pantalla dividida");
                return;
            }
            if (!Mathf.Approximately(split.LeftCamera.rect.width, 0.5f) || !Mathf.Approximately(split.RightCamera.rect.x, 0.5f))
                problems.Add($"{id}: las cámaras no dividen la pantalla en dos mitades");
            var leftBrain = split.LeftCamera.GetComponent<CinemachineBrain>();
            var rightBrain = split.RightCamera.GetComponent<CinemachineBrain>();
            if (leftBrain == null || split.LeftRig == null || split.LeftRig.Vcam == null ||
                leftBrain.ActiveVirtualCamera?.VirtualCameraGameObject != split.LeftRig.Vcam.gameObject)
                problems.Add($"{id}: la mitad izquierda no usa la cámara de la Azul (activa: {leftBrain?.ActiveVirtualCamera?.Name ?? "ninguna"})");
            if (rightBrain == null || split.RightRig == null || split.RightRig.Vcam == null ||
                rightBrain.ActiveVirtualCamera?.VirtualCameraGameObject != split.RightRig.Vcam.gameObject)
                problems.Add($"{id}: la mitad derecha no usa la cámara de la Naranja (activa: {rightBrain?.ActiveVirtualCamera?.Name ?? "ninguna"})");
            for (int team = 0; team < 2; team++)
            {
                var cam = split.CameraFor(team);
                var view = cam.WorldToViewportPoint(mode.Rafts[team].transform.position);
                if (view.z <= 0f || view.x < 0.05f || view.x > 0.95f || view.y < 0.05f || view.y > 0.95f)
                    problems.Add($"{id}: la balsa {team} no está en su mitad ({view})");
            }
        }

        // PV-86 TAREA 5: en la Carrera por Equipos de W1-3 las balsas atravesaban los puentes (el tablero y sus arcos no
        // tenían collider). Las dos balsas, a la velocidad máxima (la del Súper Pedo, 14 m/s), contra cada puente por 5
        // carriles y en diagonal contra los muros del cauce: nunca se meten dentro y por el centro se sigue pasando.
        [UnityTest, Timeout(300000)]
        public IEnumerator W1_3_BothRaftsHitBridgesAndWallsAtFullSpeed()
        {
            yield return Load("N03_W1-3_RioCiudad", "W1-3");
            EndlessTestRig.SetSpeed(1f);
            var level = LevelManager.Current;
            yield return WaitForRunning(level);
            foreach (var raft in mode.Rafts)
                foreach (var seat in raft.GetComponent<RaftSeats>().Crew)
                {
                    var brain = seat.GetComponent<Bots.BotBrain>();
                    if (brain != null)
                        brain.enabled = false;
                }
            var flow = Object.FindFirstObjectByType<FlowSpline>();
            var bridges = new List<Collider>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("Puente_") && !t.name.EndsWith("_Pilar") && t.GetComponent<MeshCollider>() != null)
                    bridges.Add(t.GetComponent<MeshCollider>());
            Assert.AreEqual(3, bridges.Count, "los 3 puentes de W1-3 tienen collider");
            foreach (var bridge in bridges)
            {
                Assert.IsFalse(bridge.isTrigger);
                Assert.IsFalse(Physics.GetIgnoreLayerCollision(GameLayers.Raft, bridge.gameObject.layer), "capa que choca con la balsa");
            }

            const float FullSpeed = 14f;
            // A 14 m/s un paso de física recorre 0,28 m: el choque puede solapar un instante hasta la mitad del pilar más
            // fino (1,2 m) antes de que el solver empuje la balsa afuera. Traspasar es cruzar o quedar incrustada.
            const float MaxTransient = 0.6f;
            var problems = new List<string>();
            float worst = 0f;
            foreach (var bridge in bridges)
            {
                int hint = 0;
                flow.GetBankFrame(bridge.bounds.center, ref hint, out var center, out var right);
                flow.GetFlow(center, ref hint, out var forward, out _);
                forward.y = 0f;
                forward.Normalize();
                float half = flow.Width * 0.5f - 1.4f;
                for (int team = 0; team < mode.Rafts.Count; team++)
                {
                    foreach (float lane in new[] { -0.8f, -0.4f, 0f, 0.4f, 0.8f })
                    {
                        var run = new RaftRun();
                        yield return run.Launch(mode.Rafts[team], center - forward * 10f + right * (lane * half), forward, FullSpeed, center.y, 2.2f);
                        if (run.Teleported)
                        {
                            Debug.Log($"PV86BRIDGE reaparición en {bridge.name} equipo {team} carril {lane} desde {run.BeforeTeleport}; se repite");
                            run = new RaftRun();
                            yield return run.Launch(mode.Rafts[team], center - forward * 10f + right * (lane * half), forward, FullSpeed, center.y, 2.2f);
                        }
                        worst = Mathf.Max(worst, run.Deepest);
                        if (run.Deepest > MaxTransient || run.Stuck > 0.15f)
                            problems.Add($"{bridge.name} equipo {team} carril {lane:+0.0;-0.0;0} se metió {run.Deepest:F2} m en {run.DeepestIn} (al final {run.Stuck:F2} m)");
                        if (lane == 0f && Vector3.Dot(run.End - center, forward) < 4f)
                            problems.Add($"{bridge.name} equipo {team}: por el centro no pasa (quedó a {Vector3.Dot(run.End - center, forward):F1} m)");
                    }
                    // Diagonal contra el muro de cada orilla, junto al puente.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var aim = (Quaternion.AngleAxis(side * 40f, Vector3.up) * forward).normalized;
                        var run = new RaftRun();
                        yield return run.Launch(mode.Rafts[team], center - forward * 16f, aim, FullSpeed, center.y, 1.6f);
                        if (run.Teleported)
                        {
                            Debug.Log($"PV86BRIDGE reaparición en {bridge.name} equipo {team} muro {side} desde {run.BeforeTeleport}; se repite");
                            run = new RaftRun();
                            yield return run.Launch(mode.Rafts[team], center - forward * 16f, aim, FullSpeed, center.y, 1.6f);
                        }
                        worst = Mathf.Max(worst, run.Deepest);
                        float off = Mathf.Abs(Vector3.Dot(run.Farthest - center, right));
                        if (run.Deepest > MaxTransient || run.Stuck > 0.15f || off > flow.Width * 0.5f + 0.6f)
                            problems.Add($"{bridge.name} equipo {team} muro {side}: dentro {run.Deepest:F2} m en {run.DeepestIn} (al final {run.Stuck:F2} m), lateral {off:F1} m");
                    }
                }
            }
            Debug.Log($"PV86BRIDGE W1-3 puentes={bridges.Count} carriles=5+2 balsas={mode.Rafts.Count} peor-solape={worst:F2} m fallos={problems.Count}");
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        // PV-86 TAREA 7: cada balsa lleva el color de su equipo (también con bots).
        [UnityTest, Timeout(120000)]
        public IEnumerator TeamRafts_WearTheirTeamColors()
        {
            yield return Load("N03_W1-3_RioCiudad", "W1-3");
            yield return WaitForRunning(LevelManager.Current);
            for (int team = 0; team < mode.Rafts.Count; team++)
            {
                var decor = mode.Rafts[team].GetComponent<RaftDecor>();
                Assert.IsNotNull(decor, $"equipo {team} con decoración");
                Assert.IsTrue(decor.HasTeam);
                Assert.AreEqual(TeamRaceMode.TeamColors[team], decor.Team);
                Assert.IsEmpty(decor.Root.GetComponentsInChildren<Collider>(true));
            }
        }

        // Lanza una balsa (sin la tripulación empujando) a velocidad fija y mide cuánto llega a meterse en el escenario.
        private sealed class RaftRun
        {
            public float Deepest;
            public string DeepestIn = "-";
            public Vector3 End;
            public float Stuck;
            // Una reaparición (checkpoint) la movió de golpe durante la tirada.
            public bool Teleported;
            public Vector3 BeforeTeleport;
            public Vector3 Farthest;
            private static readonly Collider[] Near = new Collider[32];

            public IEnumerator Launch(RaftController raft, Vector3 from, Vector3 direction, float speed, float waterY, float seconds)
            {
                var body = raft.Body;
                var rotation = Quaternion.LookRotation(direction);
                from.y = waterY + 0.35f;
                body.isKinematic = true;
                raft.ResetProtectedMotion();
                body.position = from;
                body.rotation = rotation;
                raft.transform.SetPositionAndRotation(from, rotation);
                Physics.SyncTransforms();
                yield return new WaitForFixedUpdate();
                body.isKinematic = false;
                body.angularVelocity = Vector3.zero;
                body.velocity = direction * speed;
                var own = raft.GetComponentsInChildren<Collider>();
                int mask = (1 << GameLayers.Environment) | (1 << GameLayers.Hazard);
                Farthest = from;
                bool touched = false;
                for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
                {
                    // Empuje constante hasta el primer choque (después manda la física).
                    if (!touched)
                        body.velocity = new Vector3(direction.x * speed, body.velocity.y, direction.z * speed);
                    var was = body.position;
                    yield return new WaitForFixedUpdate();
                    if ((body.position - was).sqrMagnitude > 25f)
                    {
                        Teleported = true;
                        BeforeTeleport = was;
                        break;
                    }
                    int count = Physics.OverlapSphereNonAlloc(body.position, 4f, Near, mask, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < count; i++)
                        foreach (var mine in own)
                        {
                            if (mine == null || mine.isTrigger || !mine.enabled)
                                continue;
                            if (Physics.ComputePenetration(mine, mine.transform.position, mine.transform.rotation, Near[i],
                                    Near[i].transform.position, Near[i].transform.rotation, out _, out float depth))
                            {
                                touched = true;
                                if (depth > Deepest)
                                {
                                    Deepest = depth;
                                    DeepestIn = Near[i].name;
                                }
                            }
                        }
                    if ((body.position - from).sqrMagnitude > (Farthest - from).sqrMagnitude)
                        Farthest = body.position;
                }
                End = body.position;
                // Solapamiento que queda al terminar (incrustada en el escenario).
                int left = Physics.OverlapSphereNonAlloc(body.position, 4f, Near, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < left; i++)
                    foreach (var mine in own)
                        if (mine != null && !mine.isTrigger && mine.enabled && Physics.ComputePenetration(mine, mine.transform.position,
                                mine.transform.rotation, Near[i], Near[i].transform.position, Near[i].transform.rotation, out _, out float depth))
                            Stuck = Mathf.Max(Stuck, depth);
                body.velocity = Vector3.zero;
            }
        }

        // ---------------------------------------------------------------- escena
        private IEnumerator Load(string scene, string id)
        {
#if UNITY_EDITOR
            sceneName = scene;
            levelFinishedEvents = 0;
            globalRespawns = 0;
            savePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gasSafariTeamRace_" + System.Guid.NewGuid().ToString("N"), "save.json");
            Services.Progression.Initialize(new SaveSystem(savePath));
            Services.Session.ClearPlayers();
            Services.Session.RunMode = ProgressionRules.MODE_TEAM_RACE;
            for (int i = 0; i < Crew.Length; i++)
            {
                var data = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>("Assets/_Project/Data/Characters/" + Crew[i] + ".asset");
                Services.Session.AddPlayer(new PlayerSlot(i, GameCatalog.Instance.playerPalette.Get(i), null, null) { IsBot = true, Character = data });
            }
            TeamRaceSeries.Reset();
            var track = GameCatalog.Instance.FindLevel(id);
            TeamRaceSeries.Begin(new[] { track, track, track });
            GameEvents.OnLevelFinished += CountFinish;
            GameEvents.OnRespawn += CountRespawn;

            mode = null;
            // Como LevelFlow: el modo se engancha al cargar la escena, antes del Start del LevelManager.
            UnityEngine.Events.UnityAction<Scene, LoadSceneMode> hook = (s, m) =>
            {
                if (s.name == scene && LevelManager.Current != null)
                    mode = ModeDirector.Attach(LevelManager.Current, ProgressionRules.MODE_TEAM_RACE) as TeamRaceMode;
            };
            SceneManager.sceneLoaded += hook;
            try
            {
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    $"Assets/_Project/Scenes/Juego/Niveles/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            }
            finally
            {
                SceneManager.sceneLoaded -= hook;
            }
            yield return null;
            Assert.IsNotNull(mode, "ModeDirector pone TeamRaceMode en una pista compatible");
            Assert.IsTrue(mode.IsReady, "el modo creó las dos balsas");
            EndlessTestRig.SetSpeed(3f);
#else
            yield break;
#endif
        }

        private void CountFinish(float time) => levelFinishedEvents++;
        private void CountRespawn() => globalRespawns++;

        private static IEnumerator WaitForRunning(LevelManager level)
        {
            float t = 0f;
            while (level.State != LevelState.Running && t < 20f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(LevelState.Running, level.State, "la carrera empieza");
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            if (sceneName == null)
                yield break;
            EndlessTestRig.SetSpeed(1f);
            GameEvents.OnLevelFinished -= CountFinish;
            GameEvents.OnRespawn -= CountRespawn;
            var raceObjects = new List<GameObject>();
            if (mode != null)
            {
                foreach (var raft in mode.Rafts)
                {
                    if (raft == null)
                        continue;
                    raceObjects.Add(raft.gameObject);
                    foreach (var seat in raft.GetComponent<RaftSeats>().Crew)
                        raceObjects.Add(seat.gameObject);
                }
            }
            // Primero la escena (cámaras y HUD), después balsas y animales, que quedaron en la escena de la prueba.
            var scene = SceneManager.GetSceneByName(sceneName);
            if (scene.IsValid() && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
            foreach (var raceObject in raceObjects)
                if (raceObject != null)
                    Object.Destroy(raceObject);
            yield return null;
            if (Services.IsReady)
            {
                Services.Session.ClearPlayers();
                Services.Session.RunMode = ProgressionRules.MODE_STORY;
            }
            TeamRaceSeries.Reset();
            string dir = System.IO.Path.GetDirectoryName(savePath);
            if (System.IO.Directory.Exists(dir))
                System.IO.Directory.Delete(dir, true);
        }
    }
}
