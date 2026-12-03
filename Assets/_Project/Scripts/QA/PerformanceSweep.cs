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
        private const double ReadyTimeout = 90;
        private static readonly string[] Levels =
        {
            "W1-1", "W1-3", "W2-2", "W2-4", "W3-1", "W3-3", "W4-2", "W4-5", "W5-1", "W5-5", "W6-2", "W6-5"
        };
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
            root = Path.Combine(root, "Screenshots", "M9-03");
#else
            string flag = Path.Combine(root, PlayerFlag);
            if (!File.Exists(flag))
                return;
#endif
            var go = new GameObject(nameof(PerformanceSweep));
            DontDestroyOnLoad(go);
            var sweep = go.AddComponent<PerformanceSweep>();
#if UNITY_EDITOR
            sweep.StartCoroutine(sweep.Run(root, Array.Empty<string>()));
#else
            sweep.StartCoroutine(sweep.Run(root, File.ReadAllText(flag).Split(new[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)));
#endif
        }

        private IEnumerator Run(string root, string[] scenes)
        {
            Directory.CreateDirectory(root);
            output = Path.Combine(root, "performance.csv");
            File.Delete(Path.Combine(root, "performance.done"));
            File.WriteAllText(output, "scene,width,height,seconds," + PerformanceSample.CsvHeader + "\n");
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
#if !UNITY_EDITOR
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
#endif
            int medium = Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
                QualitySettings.SetQualityLevel(medium, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            File.AppendAllText(Path.Combine(root, "hardware.txt"), "Quality " + QualitySettings.names[QualitySettings.GetQualityLevel()] + "\n");

            foreach (string id in scenes.Length == 0 ? Levels : scenes)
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

            double readyAt = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - readyAt < WarmupSeconds)
                yield return null;

            using var sample = new PerformanceSample();
            double seconds = 0;
            double start = Time.realtimeSinceStartupAsDouble;
            while (seconds < SampleSeconds && Time.realtimeSinceStartupAsDouble - start < SampleSeconds * 2)
            {
                yield return null;
                if (SceneManager.GetActiveScene() != measuringScene || SceneLoader.IsLoading || !isPlaying())
                    continue;
                var frame = Time.unscaledDeltaTime;
                sample.AddFrame(frame);
                seconds += frame;
            }

            if (seconds < SampleSeconds)
            {
                failed = true;
                Debug.LogError("M9-03: muestra incompleta en " + scene);
            }
            File.AppendAllText(output, string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3:F2},{4}\n",
                scene, Screen.width, Screen.height, seconds, sample.ToCsv()));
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
