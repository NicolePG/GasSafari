using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // PV-86: pulpo (W1-1, W1-2, W1-3) y dragón (W1-4) en Historia, solo con bots, con dos humanos locales y sin atascos.
    public sealed class StoryBossTests
    {
        private static readonly string[] Crew = { "Alex", "Marty", "Melman", "Gloria" };
        private static readonly string[] BossLevels = { "W1-1", "W1-2", "W1-3", "W1-4" };
        private static readonly Dictionary<string, string> Scenes = new Dictionary<string, string>
        {
            { "W1-1", "N01_W1-1_FuentesZoo" }, { "W1-2", "N02_W1-2_Alcantarillas" },
            { "W1-3", "N03_W1-3_RioCiudad" }, { "W1-4", "N04_W1-4_MercadoFlotante" }
        };

        private readonly List<InputDevice> devices = new List<InputDevice>();
        private string loadedScene;

        [UnityTest, Timeout(420000)]
        public IEnumerator BotsFightTheBossAndTheChannelOpens([ValueSource(nameof(BossLevels))] string id)
        {
            AddBots(4);
            yield return Load(id);
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            Assert.IsNotNull(boss, $"{id} tiene jefe de Historia");
            Assert.AreEqual(id == "W1-4" ? StoryBossKind.Dragon : StoryBossKind.Octopus, boss.State.Kind);
            Assert.AreEqual(BossPhase.Waiting, boss.State.Phase);
            Assert.IsNotNull(GameObject.Find(id == "W1-4" ? "DragonIcon" : "OctopusIcon"), "icono en la barra de recorrido");

            int appeared = 0, defeated = 0;
            boss.Appeared += () => appeared++;
            boss.Defeated += () => defeated++;
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            SetSpeed(3f);
            yield return WaitGame(() => boss.State.Phase != BossPhase.Waiting, 25f);
            Assert.AreNotEqual(BossPhase.Waiting, boss.State.Phase, "aparece en la antepenúltima marca");
            Assert.IsTrue(boss.BlocksCourse, "bloquea el cauce mientras pelea");
            yield return null;
            Assert.AreEqual(1, appeared);
            var bar = GameObject.Find("StoryBossBar");
            Assert.IsNotNull(bar, "barra de vida arriba al centro");

            float start = Time.time;
            yield return WaitGame(() => boss.State.Phase >= BossPhase.Defeated, level.Raft.Balance.bossGiveUpTime + 12f);
            var state = boss.State;
            Debug.Log($"PV86BOSS {id} {state.Kind} fase={state.Phase} vida={state.Health:F0}/{state.MaxHealth:F0} " +
                $"aciertos={state.Hits} equipo={state.TeamHits} t={Time.time - start:F1}s");
            Assert.GreaterOrEqual(state.Phase, BossPhase.Defeated, "se vence o se rinde (anti soft-lock)");
            Assert.Greater(state.Hits, 0, "los bots le hacen daño");
            Assert.Less(state.Health, state.MaxHealth);
            Assert.IsFalse(boss.BlocksCourse, "el cauce se abre");
            if (state.Phase == BossPhase.Defeated)
                Assert.AreEqual(1, defeated);

            var anchor = state.Anchor;
            var forward = Quaternion.Euler(0f, state.Yaw, 0f) * Vector3.forward;
            yield return WaitGame(() => Vector3.Dot(level.Raft.Body.position - anchor, forward) > 4f, 45f);
            Assert.Greater(Vector3.Dot(level.Raft.Body.position - anchor, forward), 4f, "la balsa sigue más allá del jefe");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator GiveUpTimerFreesTheChannel()
        {
            AddBots(1);
            yield return Load("W1-1");
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<Bots.BotBrain>().enabled = false;
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            SetSpeed(4f);
            yield return WaitGame(() => boss.State.IsFighting, 25f);
            Assert.IsTrue(boss.State.IsFighting);
            int retreated = 0;
            boss.Retreated += () => retreated++;
            yield return WaitGame(() => boss.State.Phase >= BossPhase.Retreating, level.Raft.Balance.bossGiveUpTime + 5f);
            Assert.AreEqual(BossPhase.Retreating, boss.State.Phase, "sin daño, se rinde a los 90 s");
            Assert.IsFalse(boss.BlocksCourse);
            yield return null;
            Assert.AreEqual(1, retreated);
            yield return WaitGame(() => boss.State.Phase == BossPhase.Gone, 5f);
            Assert.AreEqual(BossPhase.Gone, boss.State.Phase);
        }

        // Dos humanos con mando en el mismo equipo: dos mangos de animales distintos en 2 s suman el bono de equipo.
        [UnityTest, Timeout(240000)]
        public IEnumerator LocalPlayers_ThrowMangosTogether()
        {
            yield return JoinPads(2);
            yield return Load("W1-1");
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            yield return WaitGame(() => boss.State.IsFighting, 20f);
            Assert.IsTrue(boss.State.IsFighting);
            HoldRaft(level);
            Assert.IsTrue(GameObject.Find("GameplayControls").GetComponentsInChildren<TMP_Text>()
                .Any(x => x.text.Contains("Recojan mangos") && x.text.Contains("Y")), "aviso con la tecla real de habilidad");

            boss.State.Ammo = 4;
            float before = boss.State.Health;
            yield return Tap((Gamepad)devices[0], GamepadButton.North);
            yield return new WaitForSeconds(0.3f);
            yield return Tap((Gamepad)devices[1], GamepadButton.North);
            yield return WaitGame(() => boss.State.Hits >= 2, 4f);
            Debug.Log($"PV86LOCAL pulpo vida {before:F0}->{boss.State.Health:F0} aciertos={boss.State.Hits} equipo={boss.State.TeamHits}");
            Assert.GreaterOrEqual(boss.State.Hits, 2, "los dos mangos aciertan");
            Assert.GreaterOrEqual(boss.State.TeamHits, 1, "combo de equipo");
            var balance = level.Raft.Balance;
            Assert.LessOrEqual(boss.State.Health, before - 2f * balance.octopusMangoDamage - balance.octopusTeamBonus + 0.01f,
                "dos mangos más el bono de equipo");
        }

        // Dos humanos: el pedo de cada uno daña al dragón y un SYNC x2 lanza el pedo grande.
        [UnityTest, Timeout(240000)]
        public IEnumerator LocalPlayers_SyncFartsHurtTheDragon()
        {
            yield return JoinPads(2);
            yield return Load("W1-4");
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            yield return WaitGame(() => boss.State.IsFighting, 20f);
            Assert.IsTrue(boss.State.IsFighting);
            HoldRaft(level);
            Assert.IsTrue(GameObject.Find("GameplayControls").GetComponentsInChildren<TMP_Text>()
                .Any(x => x.text.Contains("Dispárenle pedos") && x.text.Contains("RT")), "aviso con la tecla real de pedo");

            int syncs = 0;
            System.Action<int, float> onSync = (players, mult) => syncs += players >= 2 ? 1 : 0;
            GameEvents.OnSync += onSync;
            try
            {
                float before = boss.State.Health;
                InputSystem.QueueStateEvent(devices[0], new GamepadState { rightTrigger = 1f });
                InputSystem.QueueStateEvent(devices[1], new GamepadState { rightTrigger = 1f });
                yield return new WaitForSeconds(0.1f);
                InputSystem.QueueStateEvent(devices[0], new GamepadState());
                InputSystem.QueueStateEvent(devices[1], new GamepadState());
                yield return WaitGame(() => boss.State.Hits >= 1, 4f);
                yield return new WaitForSeconds(1.5f);
                Debug.Log($"PV86LOCAL dragón vida {before:F0}->{boss.State.Health:F0} aciertos={boss.State.Hits} equipo={boss.State.TeamHits} sync={syncs}");
                Assert.Greater(boss.State.Hits, 0, "los pedos llegan al dragón");
                Assert.Less(boss.State.Health, before);
                if (syncs > 0)
                    Assert.GreaterOrEqual(boss.State.TeamHits, 1, "el SYNC x2 cuenta como golpe de equipo");
            }
            finally
            {
                GameEvents.OnSync -= onSync;
            }
        }

        // TAREA 1 (PV-86): el jefe sale en un tramo sin piezas sólidas ni móviles (o se ocultan las que lo invaden), su
        // cierre está en la capa Boss (solo choca con balsa y animales) y ninguna pared móvil lo toca durante la pelea.
        [UnityTest, Timeout(240000)]
        public IEnumerator NothingInTheLevelTouchesTheBoss([ValueSource(nameof(BossLevels))] string id)
        {
            AddBots(1);
            yield return Load(id);
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<Bots.BotBrain>().enabled = false;
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            SetSpeed(2f);
            yield return WaitGame(() => boss.State.IsVisible, 20f);
            Assert.IsTrue(boss.State.IsVisible);
            Assert.AreEqual(GameLayers.Boss, boss.Blocker.layer, "cierre en la capa Boss");
            Assert.AreNotEqual(GameLayers.Environment, GameLayers.Boss, "existe la capa Boss");
            foreach (int other in new[] { GameLayers.Environment, GameLayers.Hazard, GameLayers.PowerUp, GameLayers.Water })
                Assert.IsTrue(Physics.GetIgnoreLayerCollision(GameLayers.Boss, other), $"el jefe no choca con la capa {other}");
            Assert.IsFalse(Physics.GetIgnoreLayerCollision(GameLayers.Boss, GameLayers.Raft), "la balsa sí choca con el jefe");
            var heading = boss.State.Heading;
            int worst = 0;
            float end = Time.time + 12f;
            while (Time.time < end && boss.State.IsVisible)
            {
                worst = Mathf.Max(worst, BossArena.FindIntruders(boss.State.Anchor, heading, boss.State.Width, null));
                if (boss.State.Kind == StoryBossKind.Octopus)
                {
                    var model = Object.FindFirstObjectByType<OctopusModel>();
                    Assert.LessOrEqual(model.transform.position.y, boss.State.Anchor.y + 0.01f, "el pulpo sale desde el agua");
                }
                yield return new WaitForSeconds(0.25f);
            }
            var names = new List<GameObject>();
            BossArena.FindIntruders(boss.State.Anchor, heading, boss.State.Width, names);
            foreach (var item in names.Take(20))
            {
                var r = item.GetComponentInChildren<Collider>();
                Debug.Log($"PV86INTRUDER {id} {item.name} capa={LayerMask.LayerToName(item.layer)} peligro={item.GetComponent<HazardBase>() != null} " +
                    $"tam={(r != null ? r.bounds.size : Vector3.zero)} pos={item.transform.position} padre={(item.transform.parent != null ? item.transform.parent.name : "-")}");
            }
            Debug.Log($"PV86ARENA {id} marca={boss.ArenaPreferredAhead:F0}m elegido={boss.ArenaChosenAhead:F0}m " +
                $"invasores-al-elegir={boss.ArenaIntruders} ocultos={boss.HiddenParts} invasores-en-pelea={worst}");
            Assert.AreEqual(0, worst, "ninguna pieza sólida o móvil invade al jefe");
        }

        // TAREA 1-2: la entrada (2-3 s) es invulnerable; luego una embestida fuerte le quita vida al pulpo y al dragón.
        [UnityTest, Timeout(240000)]
        public IEnumerator EntryIsInvulnerableAndRammingHurts([Values("W1-1", "W1-4")] string id)
        {
            AddBots(1);
            yield return Load(id);
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<Bots.BotBrain>().enabled = false;
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            yield return WaitGame(() => boss.State.Phase == BossPhase.Entering, 20f);
            Assert.AreEqual(BossPhase.Entering, boss.State.Phase);
            HoldRaft(level, 2f);
            GameEvents.RaiseRaftImpact(level.Raft, 20f);
            if (boss is OctopusEncounter octopus)
            {
                boss.State.Ammo = 3;
                Assert.IsFalse(octopus.UseAbility(level.Avatars[0]), "sin lanzar mangos durante la entrada");
            }
            Assert.AreEqual(boss.State.MaxHealth, boss.State.Health, "invulnerable al salir");
            float entering = Time.time;
            yield return WaitGame(() => boss.State.IsFighting, 6f);
            float entry = Time.time - entering;
            Assert.IsTrue(boss.State.IsFighting);
            Debug.Log($"PV86ENTRY {id} {boss.State.Kind} entrada={entry:F1}s vida={boss.State.MaxHealth:F0}");
            Assert.That(entry, Is.InRange(1.5f, 3.2f), "entrada de 2 a 3 s");
            HoldRaft(level, 2f);
            yield return new WaitForSeconds(0.8f);
            float before = boss.State.Health;
            GameEvents.RaiseRaftImpact(level.Raft, 20f);
            Assert.Less(boss.State.Health, before, "la embestida le quita vida");
            var balance = level.Raft.Balance;
            Assert.AreEqual(boss.State.Kind == StoryBossKind.Octopus ? balance.octopusRamDamage : balance.dragonRamDamage,
                before - boss.State.Health, 0.01f);
            Assert.AreEqual(120f, balance.bossGiveUpTime, 0.01f, "rendición a los 120 s");
        }

        // TAREA 2: el dragón se posa sobre el agua frente a la balsa, bajo, y se ve completo desde la cámara normal.
        [UnityTest, Timeout(240000)]
        public IEnumerator DragonSitsOverTheWaterInView()
        {
            AddBots(1);
            yield return Load("W1-4");
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<Bots.BotBrain>().enabled = false;
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            yield return WaitGame(() => boss.State.IsFighting, 20f);
            HoldRaft(level, 3f);
            yield return new WaitForSeconds(2.5f);
            var state = boss.State;
            var forward = state.Heading * Vector3.forward;
            float above = state.BodyPosition.y - state.Anchor.y;
            float ahead = Vector3.Dot(state.BodyPosition - state.Anchor, forward);
            var camera = Camera.main;
            var model = Object.FindFirstObjectByType<DragonModel>();
            var bounds = new Bounds(model.transform.position, Vector3.zero);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                bounds.Encapsulate(renderer.bounds);
            var low = camera.WorldToViewportPoint(bounds.min);
            var high = camera.WorldToViewportPoint(bounds.max);
            var raftPos = level.Raft.Body.position;
            Debug.Log($"PV86CAM cam-balsa={camera.transform.position - raftPos} pitch={camera.transform.eulerAngles.x:F1} fov={camera.fieldOfView:F1} " +
                $"aspect={camera.aspect:F2} dragon-balsa={state.BodyPosition - raftPos}");
            Debug.Log($"PV86DRAGON sobre-agua={above:F1}m delante={ahead:F1}m vista=({low.x:F2},{low.y:F2})-({high.x:F2},{high.y:F2}) " +
                $"tam={bounds.size}");
            Assert.That(above, Is.InRange(0.5f, 7f), "posado bajo sobre el agua");
            Assert.That(ahead, Is.InRange(2f, 14f), "frente a la balsa, detrás del cierre");
            var center = camera.WorldToViewportPoint(bounds.center);
            Assert.That(center.z, Is.GreaterThan(0f), "delante de la cámara");
            Assert.That(center.x, Is.InRange(0.15f, 0.85f));
            Assert.That(center.y, Is.InRange(0.15f, 0.9f));
            // Las 8 esquinas de cada pieza del modelo caben en pantalla: se ve completo.
            float top = 0f, bottom = 1f, left = 1f, right = 0f;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var b = renderer.bounds;
                if (b.max.y < boss.State.Anchor.y)
                    continue; // bajo el agua no se ve
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? Mathf.Max(b.min.y, boss.State.Anchor.y) : b.max.y,
                        (i & 4) == 0 ? b.min.z : b.max.z);
                    var view = camera.WorldToViewportPoint(corner);
                    top = Mathf.Max(top, view.y);
                    bottom = Mathf.Min(bottom, view.y);
                    left = Mathf.Min(left, view.x);
                    right = Mathf.Max(right, view.x);
                }
            }
            Debug.Log($"PV86DRAGON piezas en pantalla x={left:F2}..{right:F2} y={bottom:F2}..{top:F2}");
            Assert.That(top, Is.LessThanOrEqualTo(1.02f), "no se sale por arriba");
            Assert.That(bottom, Is.GreaterThanOrEqualTo(-0.02f), "no se sale por abajo");
            Assert.That(left, Is.GreaterThanOrEqualTo(-0.02f), "no se sale por la izquierda");
            Assert.That(right, Is.LessThanOrEqualTo(1.02f), "no se sale por la derecha");
        }

        // TAREA 3: aviso de 7 s en cada aparición, recordatorio fijo bajo la barra y pista de mangos.
        [UnityTest, Timeout(240000)]
        public IEnumerator BossHintsStayClear()
        {
            yield return JoinPads(1);
            yield return Load("W1-1");
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            yield return WaitGame(() => boss.State.IsFighting, 20f);
            HoldRaft(level);
            yield return null;
            var hints = GameObject.Find("GameplayControls").GetComponentsInChildren<TMP_Text>();
            Assert.IsTrue(hints.Any(x => x.text.Contains("Recojan mangos") && x.text.Contains("Choca")), "aviso del pulpo");
            var bar = Object.FindFirstObjectByType<UI.BossHealthBar>();
            yield return new WaitForSeconds(0.5f);
            Assert.IsNotNull(bar.ReminderText);
            StringAssert.Contains("Lanza mangos", bar.ReminderText);
            StringAssert.Contains("Y", bar.ReminderText);
            yield return new WaitForSecondsRealtime(7.5f);
            hints = GameObject.Find("GameplayControls").GetComponentsInChildren<TMP_Text>();
            Assert.IsTrue(hints.Any(x => x.text.Contains("Mangos de munición")), "pista corta de los mangos");
        }

        // Capturas 16:9 y 16:10: el jefe saliendo y la pelea con la barra y la pista (Screenshots/PV-86, no se suben).
        [UnityTest, Explicit("Capturas de los jefes de Historia"), Timeout(180000)]
        public IEnumerator CaptureBoss([Values("W1-1", "W1-4")] string id)
        {
            const string folder = "Screenshots/PV-86";
            System.IO.Directory.CreateDirectory(folder);
            yield return JoinPads(1);
            for (int i = 1; i < 4; i++)
                Services.Session.AddPlayer(new PlayerSlot(i, Color.white, null, null) { IsBot = true, Character = Character(Crew[i]) });
            yield return Load(id);
            var level = LevelManager.Current;
            var boss = level.StoryBoss;
            string name = boss.State.Kind == StoryBossKind.Octopus ? "Pulpo" : "Dragon";
            ReachCheckpoint(level, boss.TriggerCheckpoint);
            // Cámara normal del juego (RaftCameraRig sin encuadre especial), sin moverla a mano.
            yield return WaitGame(() => boss.State.Phase == BossPhase.Entering && boss.State.PhaseTime > 1.6f, 20f);
            yield return TutorialCaptureTests.Capture($"PV-86-{name}-llega-16x9", 1920, 1080, folder);
            var forward = Quaternion.Euler(0f, boss.State.Yaw, 0f) * Vector3.forward;
            yield return WaitGame(() => boss.State.IsFighting &&
                Vector3.Dot(boss.State.Anchor - level.Raft.Body.position, forward) < 9f, 20f);
            yield return new WaitForSeconds(0.8f);
            yield return TutorialCaptureTests.Capture($"PV-86-{name}-pelea-16x9", 1920, 1080, folder);
            yield return TutorialCaptureTests.Capture($"PV-86-{name}-pelea-16x10", 1920, 1200, folder);
            Assert.IsNotNull(GameObject.Find("StoryBossBar"));
        }

        private static void AddBots(int count)
        {
#if UNITY_EDITOR
            Services.Session.ClearPlayers();
            for (int i = 0; i < count; i++)
                Services.Session.AddPlayer(new PlayerSlot(i, Color.white, null, null) { IsBot = true, Character = Character(Crew[i]) });
#endif
        }

        private static CharacterData Character(string name)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>("Assets/_Project/Data/Characters/" + name + ".asset");
#else
            return null;
#endif
        }

        private IEnumerator JoinPads(int count)
        {
            Services.Session.ClearPlayers();
            Services.InputHub.EnableJoining();
            for (int i = 0; i < count; i++)
            {
                var pad = InputSystem.AddDevice<Gamepad>();
                devices.Add(pad);
                yield return Tap(pad, GamepadButton.South);
            }
            Services.InputHub.DisableJoining();
            Assert.AreEqual(count, Services.Session.Players.Count);
            for (int i = 0; i < count; i++)
                Services.Session.Players[i].Character = Character(Crew[i]);
        }

        private static IEnumerator Tap(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState(button));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
        }

        private IEnumerator Load(string id)
        {
#if UNITY_EDITOR
            UI.GameplayControlHints.ResetSession();
            Services.Session.ModeId = Services.Session.RunMode = ProgressionRules.MODE_STORY;
            loadedScene = Scenes[id];
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                $"Assets/_Project/Scenes/Juego/Niveles/{loadedScene}.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            var level = LevelManager.Current;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (level.State != LevelState.Running && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(LevelState.Running, level.State);
#else
            yield break;
#endif
        }

        internal static void ReachCheckpoint(LevelManager level, int index)
        {
            var point = level.Checkpoints.Active[index];
            var raft = level.Raft;
            raft.Body.velocity = Vector3.zero;
            raft.Body.angularVelocity = Vector3.zero;
            raft.Body.position = point.transform.position;
            raft.Body.rotation = point.transform.rotation;
            raft.transform.SetPositionAndRotation(raft.Body.position, raft.Body.rotation);
            Physics.SyncTransforms();
            level.Checkpoints.Reach(point, raft);
        }

        // La balsa quieta frente al jefe: los lanzamientos de la prueba no dependen de cómo navegue.
        private static void HoldRaft(LevelManager level, float back = 12f)
        {
            var boss = level.StoryBoss;
            var forward = Quaternion.Euler(0f, boss.State.Yaw, 0f) * Vector3.forward;
            var raft = level.Raft;
            var spot = boss.State.Anchor - forward * back;
            if (WaterSurface.TryGetChannelHeight(spot, out float y))
                spot.y = y;
            raft.Body.velocity = Vector3.zero;
            raft.Body.angularVelocity = Vector3.zero;
            raft.Body.position = spot;
            raft.Body.rotation = Quaternion.LookRotation(forward);
            raft.transform.SetPositionAndRotation(raft.Body.position, raft.Body.rotation);
            Physics.SyncTransforms();
        }

        private static IEnumerator WaitGame(System.Func<bool> ready, float gameSeconds)
        {
            float deadline = Time.time + gameSeconds;
            float realDeadline = Time.realtimeSinceStartup + gameSeconds + 30f;
            while (!ready() && Time.time < deadline && Time.realtimeSinceStartup < realDeadline)
                yield return null;
        }

        private static void SetSpeed(float scale)
        {
            if (Services.TimeController != null)
                Services.TimeController.SetBaseScale(scale);
            else
                Time.timeScale = scale;
        }

        [UnityTearDown]
        public IEnumerator Leave()
        {
            SetSpeed(1f);
            var level = LevelManager.Current;
            if (level != null)
            {
                foreach (var avatar in level.Avatars)
                    if (avatar != null)
                        Object.Destroy(avatar.gameObject);
                if (level.Raft != null)
                    Object.Destroy(level.Raft.gameObject);
            }
            if (loadedScene != null && SceneManager.GetSceneByName(loadedScene).isLoaded)
                yield return SceneManager.UnloadSceneAsync(loadedScene);
            loadedScene = null;
            Services.InputHub.DisableJoining();
            foreach (var slot in Services.Session.Players.ToArray())
                if (slot.Input != null)
                    Object.Destroy(slot.Input.gameObject);
            yield return null;
            foreach (var device in devices)
                InputSystem.RemoveDevice(device);
            devices.Clear();
            Services.Session.ClearPlayers();
            yield return null;
            yield return null;
        }
    }
}
