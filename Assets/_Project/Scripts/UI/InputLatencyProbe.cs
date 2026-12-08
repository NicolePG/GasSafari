using System.Collections;
using System.Collections.Generic;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GasSafari.UI
{
    // PV-83: mide entrada → movimiento de la balsa. Con "-gassafari-latency" el ejecutable carga W1-1 con un jugador de
    // teclado (sin bots), simula W (ráfaga hacia la proa) y un toque de Espacio, escribe "LATENCY ..." en Player.log y se
    // cierra. Las pruebas de PlayMode usan Measure con un teclado virtual. Sin el argumento no hace nada.
    public static class InputLatencyProbe
    {
        private const string ARG = "-gassafari-latency";
        private const int TRIALS = 6;

        public struct Sample
        {
            public double Seen, Feedback, Physics, Visible;
            public int SeenFrames, FeedbackFrames, PhysicsFrames, VisibleFrames;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (Application.isEditor)
                return;
            foreach (string arg in System.Environment.GetCommandLineArgs())
            {
                if (arg != ARG)
                    continue;
                var go = new GameObject("InputLatencyProbe");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<Runner>().StartCoroutine(Run());
                return;
            }
        }

        private class Runner : MonoBehaviour { }

        private static IEnumerator Run()
        {
            float start = Time.realtimeSinceStartup;
            while (!Services.IsReady || GameCatalog.Instance == null || Services.InputHub == null)
                yield return null;
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                Debug.Log("LATENCY ERROR sin teclado");
                Application.Quit(1);
                yield break;
            }
            Services.Session.ClearPlayers();
            Services.InputHub.EnableJoining();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Services.InputHub.DisableJoining();
            if (Services.Session.Players.Count == 0)
            {
                Debug.Log("LATENCY ERROR no se unió el teclado");
                Application.Quit(1);
                yield break;
            }
            Services.Session.Players[0].Character = GameCatalog.Instance.characters[0];
            SceneLoader.LoadLevel(GameCatalog.Instance.FindLevel("W1-1"));
            while ((SceneLoader.IsLoading || LevelManager.Current == null) && Time.realtimeSinceStartup - start < 120f)
                yield return null;
            var level = LevelManager.Current;
            if (level == null)
            {
                Debug.Log("LATENCY ERROR el nivel no cargó");
                Application.Quit(1);
                yield break;
            }
            level.SkipIntro();
            while (level.State != LevelState.Running && Time.realtimeSinceStartup - start < 120f)
                yield return null;
            yield return new WaitForSecondsRealtime(1f);

            var report = new List<string>();
            yield return Measure(level.Avatars[0], level.Raft, keyboard, report);
            foreach (string line in report)
                Debug.Log(line);
            Application.Quit(0);
        }

        // W sostenido (ráfaga hacia la proa) y toque de Espacio (el toque sale al soltar, < 0.15 s).
        public static IEnumerator Measure(PlayerAvatar avatar, RaftController raft, Keyboard keyboard, List<string> report)
        {
            report.Add($"LATENCY fps≈{1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f):F0} fixedDelta={Time.fixedDeltaTime * 1000f:F0} ms interpolación={raft.Body.interpolation}");
            foreach (var key in new[] { Key.W, Key.Space })
            {
                var samples = new List<Sample>();
                for (int i = 0; i < TRIALS; i++)
                {
                    var result = new Sample[1];
                    yield return Trial(avatar, raft, keyboard, key, result);
                    samples.Add(result[0]);
                    yield return new WaitForSecondsRealtime(1.2f);
                }
                report.Add($"LATENCY {key} " + Summary(samples));
            }
        }

        private static IEnumerator Trial(PlayerAvatar avatar, RaftController raft, Keyboard keyboard, Key key, Sample[] result)
        {
            var thruster = avatar.GetComponent<FartThruster>();
            var body = raft.Body;
            // Ruido de la corriente y el oleaje antes de pulsar: el umbral queda por encima.
            float noise = 0f;
            var before = body.velocity;
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                noise = Mathf.Max(noise, (body.velocity - before).magnitude);
                before = body.velocity;
            }
            float threshold = Mathf.Max(0.05f, noise * 2f);
            var v0 = body.velocity;
            var p0 = raft.transform.position;
            int frame0 = Time.frameCount;
            bool fired = false;
            void OnFarted(FartType type, float impulse, float multiplier) => fired = true;
            thruster.Farted += OnFarted;

            double t0 = Time.realtimeSinceStartupAsDouble;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            var sample = new Sample { Seen = -1, Feedback = -1, Physics = -1, Visible = -1 };
            bool released = false;
            while (Time.realtimeSinceStartupAsDouble - t0 < 0.7)
            {
                yield return null;
                double ms = (Time.realtimeSinceStartupAsDouble - t0) * 1000.0;
                int frames = Time.frameCount - frame0;
                var cmd = avatar.Command;
                if (sample.Seen < 0 && (cmd.FartHeld || cmd.Swim.y > 0.5f))
                {
                    sample.Seen = ms;
                    sample.SeenFrames = frames;
                }
                if (key == Key.Space && !released && ms >= 80.0)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    released = true;
                }
                if (sample.Feedback < 0 && (fired || thruster.IsBlasting || thruster.IsPressing))
                {
                    sample.Feedback = ms;
                    sample.FeedbackFrames = frames;
                }
                float elapsed = (float)(ms / 1000.0);
                if (sample.Physics < 0 && (body.velocity - v0).magnitude > threshold)
                {
                    sample.Physics = ms;
                    sample.PhysicsFrames = frames;
                }
                var predicted = p0 + v0 * elapsed;
                var drift = raft.transform.position - predicted;
                drift.y = 0f;
                if (sample.Visible < 0 && drift.magnitude > Mathf.Max(0.02f, threshold * elapsed))
                {
                    sample.Visible = ms;
                    sample.VisibleFrames = frames;
                }
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            thruster.Farted -= OnFarted;
            result[0] = sample;
        }

        private static string Summary(List<Sample> samples)
        {
            string Part(string name, System.Func<Sample, double> ms, System.Func<Sample, int> frames)
            {
                var values = new List<double>();
                var frameValues = new List<int>();
                foreach (var s in samples)
                {
                    if (ms(s) >= 0)
                    {
                        values.Add(ms(s));
                        frameValues.Add(frames(s));
                    }
                }
                if (values.Count == 0)
                    return name + "=—";
                values.Sort();
                frameValues.Sort();
                return $"{name}={values[values.Count / 2]:F0} ms ({frameValues[frameValues.Count / 2]} fr, {values[0]:F0}–{values[values.Count - 1]:F0})";
            }
            return Part("entrada", s => s.Seen, s => s.SeenFrames) + " · " + Part("respuesta", s => s.Feedback, s => s.FeedbackFrames)
                   + " · " + Part("velocidad", s => s.Physics, s => s.PhysicsFrames) + " · " + Part("posición", s => s.Visible, s => s.VisibleFrames)
                   + $" · n={samples.Count}";
        }
    }
}
