using System;
using System.Collections;
using System.IO;
using System.Linq;
using Cinemachine;
using GasSafari.Bots;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.UI;
using GasSafari.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GasSafari.Tests
{
    public class JuiceEffectsTests : MenuTestBase
    {
        private Scene loaded;
        private bool capture;

        [UnityTest, Timeout(120000)]
        public IEnumerator Feedback_RespondsToGameplayAndAccessibility([Values(1, 2)] int crew)
        {
            capture = crew == 1 && File.Exists(Path.Combine("Screenshots", "M9-01", "capture.enabled"));
            yield return CheckSelection();
            App.gameObject.SetActive(false);

            var data = Catalog.FindLevel("W1-1");
            for (int i = 0; i < crew; i++)
                Services.Session.AddPlayer(new PlayerSlot(i, Catalog.playerPalette.Get(i), null, null)
                    { IsBot = true, Character = Catalog.characters[i] });
            yield return SceneManager.LoadSceneAsync(data.sceneName, LoadSceneMode.Additive);
            loaded = SceneManager.GetSceneByName(data.sceneName);
            SceneManager.SetActiveScene(loaded);
            // M9-06: con el menú desactivado, W1-1 aditivo debe quedar con un solo EventSystem activo.
            Assert.AreEqual(1, EventSystemLeakTests.ActiveEventSystems(), "un solo EventSystem activo con W1-1 aditivo");
            var level = LevelManager.Current;
            level.SkipIntro();
            yield return Await(() => level.State == LevelState.Running, "el nivel no empezó");

            foreach (var avatar in level.Avatars)
            {
                var bot = avatar.GetComponent<BotBrain>();
                if (bot != null)
                    bot.enabled = false;
                avatar.SetCommandSource(avatar.gameObject.AddComponent<ScriptedCommandSource>());
            }

            yield return new WaitForSecondsRealtime(1f);
            yield return CheckBlast(level.Avatars[0].GetComponent<ScriptedCommandSource>());
            yield return CheckFlash(level);
            // PV-82: tras el Súper Pedo la balsa queda protegida unos segundos (el barrido la frena antes
            // de los muros). El choque se prueba después, como un choque real fuera de esa ventana.
            yield return Await(() => !level.Raft.Buoyancy.IsAirborne, "la balsa no aterrizó tras el Súper Pedo");
            yield return new WaitForSeconds(4f);
            yield return CheckImpact(level);
            yield return CheckStars();
        }

        [UnityTearDown]
        public IEnumerator UnloadLevel()
        {
            if (loaded.IsValid() && loaded.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loaded);
        }

        private IEnumerator CheckSelection()
        {
            var menu = App.Get<MainMenuScreen>();
            App.Select(menu.ShopButton);
            yield return Await(() => menu.ShopButton.transform.localScale.x > 1.085f, "la selección no rebotó");
            yield return Capture("05-seleccion");

            Data.settings.shake = false;
            GameSettings.Apply(Data.settings);
            App.Select(menu.PlayButton);
            Assert.AreEqual(1.06f, menu.PlayButton.transform.localScale.x, 0.001f);
            yield return new WaitForSecondsRealtime(0.20f);
            Assert.AreEqual(1.06f, menu.PlayButton.transform.localScale.x, 0.001f);
            Data.settings.shake = true;
            GameSettings.Apply(Data.settings);
        }

        private IEnumerator CheckBlast(ScriptedCommandSource command)
        {
            var settings = Services.Vfx.Library;
            var blast = command.GetComponent<Characters.FartThruster>();
            command.Command.FartHeld = true;
            yield return Await(() => blast.IsBlasting, "la ráfaga no empezó");
            var effect = Object.FindObjectsByType<PooledVfx>(FindObjectsSortMode.None).Single(fx => fx.Id == VfxId.FartBlast);
            var particles = effect.GetComponent<ParticleSystem>();
            Assert.GreaterOrEqual(particles.particleCount, settings.BlastStartParticles);
            yield return new WaitForSecondsRealtime(0.17f);
            yield return Capture("02-inicio-rafaga");
            int before = particles.particleCount;
            command.Command.FartHeld = false;
            yield return Await(() => !blast.IsBlasting && particles.particleCount > before, "faltan las partículas finales de la ráfaga");
            yield return new WaitForSecondsRealtime(0.12f);
            yield return Capture("03-fin-rafaga");
        }

        private IEnumerator CheckFlash(LevelManager level)
        {
            var overlay = GameObject.Find("SuperFartFlash").GetComponent<Image>();
            var meter = level.Raft.GetComponent<Team.TeamMeter>();
            meter.Set(meter.Max);
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<ScriptedCommandSource>().Command.SuperHeld = true;
            yield return Await(() => overlay.enabled && !meter.IsFull, "el Súper Pedo no disparó el destello");
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<ScriptedCommandSource>().Command.SuperHeld = false;
            yield return Capture("04-super-pedo");
            yield return Await(() => !overlay.enabled, "el destello no se apagó");

            Data.settings.reduceFlashes = true;
            GameSettings.Apply(Data.settings);
            GameEvents.RaiseSuperFart(1f);
            Assert.IsFalse(overlay.enabled);
            Data.settings.reduceFlashes = false;
            GameSettings.Apply(Data.settings);
            yield return new WaitForSecondsRealtime(1f);
        }

        private IEnumerator CheckImpact(LevelManager level)
        {
            var raft = level.Raft;
            var rig = Object.FindFirstObjectByType<RaftCameraRig>();
            Assert.AreSame(raft, rig.Raft);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Obstáculo de prueba";
            wall.layer = GameLayers.Environment;
            var forward = raft.transform.forward;
            wall.transform.SetPositionAndRotation(raft.Body.position + forward * (raft.Radius + 2f), raft.transform.rotation);
            wall.transform.localScale = new Vector3(5f, 1.6f, 0.4f);
            float impact = 0f;
            void OnImpact(Raft.RaftController source, float speed)
            {
                if (source == raft)
                    impact = Mathf.Max(impact, speed);
            }
            GameEvents.OnRaftImpact += OnImpact;
            try
            {
                raft.Body.velocity = forward * 13f;
                yield return Await(() => impact >= Services.Vfx.Library.ImpactSpeed, "no se registró el choque fuerte");
                yield return Await(() => CinemachineImpulseManager.Instance.GetImpulseAt(Camera.main.transform.position, false, 1, out _, out _),
                    "el choque no produjo impulso de cámara");
                yield return Capture("01-impacto");
            }
            finally
            {
                GameEvents.OnRaftImpact -= OnImpact;
                Object.Destroy(wall);
            }
        }

        private IEnumerator CheckStars()
        {
            var screen = Object.FindFirstObjectByType<ResultsScreen>();
            screen.Show(new LevelResults { Time = 245f, Stars = 3, MangoTotal = 3, Beans = 20 });
            var glow = GameObject.Find("StarGlow1").GetComponent<Image>();
            yield return Await(() => glow.enabled, "la primera estrella no se iluminó");
            yield return new WaitForSecondsRealtime(0.13f);
            yield return Capture("06-estrella");
            yield return Await(() => screen.StarsRevealed == 3, "faltan estrellas");

            Data.settings.reduceFlashes = true;
            GameSettings.Apply(Data.settings);
            screen.Show(new LevelResults { Time = 245f, Stars = 1 });
            yield return Await(() => screen.StarsRevealed == 1, "la estrella debe aparecer con destellos reducidos");
            Assert.IsFalse(glow.enabled);
        }

        private IEnumerator Capture(string name)
        {
            if (!capture)
                yield break;
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine("Screenshots", "M9-01", name + ".png"), texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        private static IEnumerator Await(Func<bool> ready, string message)
        {
            float until = Time.realtimeSinceStartup + 8f;
            while (!ready() && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsTrue(ready(), message);
        }
    }
}
