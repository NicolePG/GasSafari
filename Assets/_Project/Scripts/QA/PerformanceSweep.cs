#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Modes;
using GasSafari.Progression;
using GasSafari.Save;
using GasSafari.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace GasSafari.QA
{
    public sealed class PerformanceSweep : MonoBehaviour
    {
        public const string EditorFlag = "GasSafari.PerformanceSweep";
        private const string PlayerFlag = "performance.enabled";
        private const double WarmupSeconds = 3;
        private const double SampleSeconds = 30;
        private bool bossOnScreen;
        private const double ReadyTimeout = 90;
        private static readonly string[] Crew = { "Alex", "Marty", "Melman", "Gloria" };

        private string output;
        private bool failed;
        private int runtimeErrors;

        private void OnEnable() => Application.logMessageReceived += CountErrors;
        private void OnDisable() => Application.logMessageReceived -= CountErrors;

        private void CountErrors(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                runtimeErrors++;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string root = Path.GetDirectoryName(Application.dataPath);
#if UNITY_EDITOR
            if (!UnityEditor.SessionState.GetBool(EditorFlag, false))
                return;
            UnityEditor.SessionState.EraseBool(EditorFlag);
            var protocol = PerformanceProtocol.Parse(Array.Empty<string>());
            root = Path.Combine(root, "Screenshots", "M9-03");
            string[] scenes = Array.Empty<string>();
#else
            string[] args = Environment.GetCommandLineArgs();
            string flag = Path.Combine(root, PlayerFlag);
            bool hasFlag = File.Exists(flag);
            if (!hasFlag && !PerformanceProtocol.Requested(args))
                return;
            var protocol = PerformanceProtocol.Parse(args);
            if (!string.IsNullOrEmpty(protocol.OutputDir))
                root = protocol.OutputDir;
            string[] scenes = hasFlag
                ? File.ReadAllText(flag).Split(new[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                : protocol.Scenes;
#endif
            var go = new GameObject(nameof(PerformanceSweep));
            DontDestroyOnLoad(go);
            var sweep = go.AddComponent<PerformanceSweep>();
            sweep.StartCoroutine(sweep.Run(root, protocol, scenes));
        }

        private IEnumerator Run(string root, PerformanceProtocol protocol, string[] scenes)
        {
            bossOnScreen = protocol.Boss;
            Directory.CreateDirectory(root);
            output = Path.Combine(root, "performance.csv");
            File.Delete(Path.Combine(root, "performance.done"));
            File.WriteAllText(output, "scene,width,height,seconds,focused_pct," + PerformanceSample.CsvHeader + "\n");
            string hardware = $"{Application.unityVersion} | {SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | " +
                              $"{SystemInfo.graphicsDeviceType} | VRAM {SystemInfo.graphicsMemorySize} MiB | RAM {SystemInfo.systemMemorySize} MiB";
            File.WriteAllText(Path.Combine(root, "hardware.txt"), hardware + "\n");
            yield return WaitFor(() => Services.IsReady && GameCatalog.Instance != null &&
                                       SceneManager.GetActiveScene().name == SceneLoader.MENU_SCENE);
            if (!Services.IsReady || GameCatalog.Instance == null || SceneManager.GetActiveScene().name != SceneLoader.MENU_SCENE)
            {
                End(false);
                yield break;
            }
            yield return null;

            var isolatedSave = Path.Combine(root, "save-" + Guid.NewGuid().ToString("N"), "save.json");
            Services.Progression.Initialize(new SaveSystem(isolatedSave));
            protocol.Apply();
            for (int i = 0; i < 10; i++)
                yield return null;
            File.AppendAllText(Path.Combine(root, "hardware.txt"), protocol.Describe() + "\n");

            foreach (string id in scenes.Length == 0 ? AllLevels() : scenes)
            {
                var level = GameCatalog.Instance.FindLevel(id);
                if (level == null)
                {
                    PartyGameData game = Array.Find(ModesConfig.Instance.partyGames, entry => entry?.sceneName == id);
                    if (game == null)
                    {
                        failed = true;
                        Debug.LogError("Escena de rendimiento desconocida: " + id);
                    }
                    else
                    {
                        yield return MeasureParty(game);
                    }
                    continue;
                }
                PrepareCrew();
                Services.Session.RunMode = ProgressionRules.MODE_STORY;
                SceneLoader.LoadLevel(level);
                yield return Measure(level.sceneName, () => LevelManager.Current != null &&
                    LevelManager.Current.State == LevelState.Running && !LevelManager.Current.IsPaused);
            }

            if (scenes.Length == 0)
                foreach (var game in ModesConfig.Instance.partyGames)
                    yield return MeasureParty(game);
            End(!failed);
        }

        private IEnumerator MeasureParty(PartyGameData game)
        {
            PrepareCrew();
            PartyCup.Reset();
            PartyLauncher.Play(game);
            yield return Measure(game.sceneName, () => PartyGameBase.Current != null && PartyGameBase.Current.State == PartyState.Playing);
        }

        private static string[] AllLevels()
        {
            var catalog = GameCatalog.Instance;
            var ids = new System.Collections.Generic.List<string>();
            if (catalog.tutorial != null)
                ids.Add(catalog.tutorial.id);
            foreach (var world in catalog.worlds)
                foreach (var level in world.levels)
                    ids.Add(level.id);
            return ids.ToArray();
        }

        private static void PrepareCrew()
        {
            Random.InitState(903);
            Services.Session.ClearPlayers();
            var catalog = GameCatalog.Instance;
            Services.Session.Difficulty = catalog.FindDifficulty("Normal");
            for (int i = 0; i < Crew.Length; i++)
            {
                var slot = new PlayerSlot(i, catalog.playerPalette.Get(i), null, null)
                {
                    IsBot = true,
                    Character = catalog.FindCharacter(Crew[i])
                };
                Services.Session.AddPlayer(slot);
            }
        }

        // PV-86: la balsa salta a la antepenúltima marca y se espera a que el jefe salga antes del calentamiento.
        private static IEnumerator BringBoss()
        {
            var level = LevelManager.Current;
            var boss = level != null ? level.StoryBoss : null;
            if (boss == null || level.Raft == null)
                yield break;
            var point = level.Checkpoints.Active[boss.TriggerCheckpoint];
            var body = level.Raft.Body;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = point.transform.position;
            body.rotation = point.transform.rotation;
            level.Raft.transform.SetPositionAndRotation(body.position, body.rotation);
            Physics.SyncTransforms();
            level.Checkpoints.Reach(point, level.Raft);
            double until = Time.realtimeSinceStartupAsDouble + 15;
            while (!boss.State.IsVisible && Time.realtimeSinceStartupAsDouble < until)
                yield return null;
            Debug.Log("PERF jefe " + boss.State.Kind + " visible=" + boss.State.IsVisible);
        }

        private IEnumerator Measure(string scene, Func<bool> isPlaying)
        {
            bool Ready() => SceneManager.GetActiveScene().name == scene && !SceneLoader.IsLoading && isPlaying();
            yield return WaitFor(Ready);
            if (!Ready())
            {
                failed = true;
                Debug.LogError("M9-03: no arrancó " + scene);
                yield break;
            }
            Scene measuringScene = SceneManager.GetActiveScene();
            if (bossOnScreen)
                yield return BringBoss();

            double readyAt = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - readyAt < WarmupSeconds)
                yield return null;

            using var sample = new PerformanceSample();
            double seconds = 0;
            double focusedSeconds = 0;
            double start = Time.realtimeSinceStartupAsDouble;
            while (seconds < SampleSeconds && Time.realtimeSinceStartupAsDouble - start < SampleSeconds * 2)
            {
                yield return null;
                if (SceneManager.GetActiveScene() != measuringScene || SceneLoader.IsLoading || !isPlaying())
                    continue;
                var frame = Time.unscaledDeltaTime;
                sample.AddFrame(frame);
                seconds += frame;
                if (Application.isFocused)
                    focusedSeconds += frame;
            }

            if (seconds < SampleSeconds)
            {
                failed = true;
                Debug.LogError("M9-03: muestra incompleta en " + scene);
            }
            File.AppendAllText(output, string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3:F2},{4:F1},{5}\n",
                scene, Screen.width, Screen.height, seconds, seconds > 0 ? 100 * focusedSeconds / seconds : 0, sample.ToCsv()));
        }

        private static IEnumerator WaitFor(Func<bool> predicate)
        {
            double start = Time.realtimeSinceStartupAsDouble;
            while (!predicate() && Time.realtimeSinceStartupAsDouble - start < ReadyTimeout)
                yield return null;
        }

        private void End(bool success)
        {
            string root = Path.GetDirectoryName(output);
            File.WriteAllText(Path.Combine(root, "runtime-errors.txt"), runtimeErrors.ToString(CultureInfo.InvariantCulture));
            success = success && runtimeErrors == 0;
            File.WriteAllText(Path.Combine(root, "performance.done"), success ? "OK" : "INCOMPLETE");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit(success ? 0 : 1);
#endif
        }
    }
}
#endif
