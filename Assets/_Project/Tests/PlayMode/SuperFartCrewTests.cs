#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using GasSafari.Bots;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Team;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // PV-86 TAREA 6: el Súper Pedo (o el empuje de una habilidad) no tira a la tripulación de su propia balsa, ni al
    // aterrizar torcido ni al chocar en pleno salto; y la red de seguridad devuelve a su asiento a un animal que quedó muy
    // lejos o hundido. Con los 5 animales (dos tripulaciones de 4) en varios niveles, nadie agarrado.
    public class SuperFartCrewTests
    {
        private static readonly string[] CrewA = { "Alex", "Marty", "Melman", "Gloria" };
        private static readonly string[] CrewB = { "Julien", "Alex", "Marty", "Melman" };

        private Scene loaded;
        private LevelManager level;
        private int falls;

        [UnityTest, Timeout(180000)]
        public IEnumerator SuperFartNeverThrowsTheCrew(
            [Values("N01_W1-1_FuentesZoo", "N06_W2-1_CajasDeriva", "N11_W3-1_PlayaLlegada", "N16_W4-1_CascadasEscalonadas")] string scene,
            [Values(0, 1)] int crewSet)
        {
            yield return Load(scene, crewSet == 0 ? CrewA : CrewB);
            var raft = level.Raft;
            var meter = raft.GetComponent<TeamMeter>();
            var scripted = new List<ScriptedCommandSource>();
            foreach (var avatar in level.Avatars)
            {
                var source = avatar.gameObject.AddComponent<ScriptedCommandSource>();
                avatar.SetCommandSource(source);
                scripted.Add(source);
            }
            yield return new WaitForSeconds(1f);

            // Recto por el cauce y, después, girado 50° hacia la orilla (aterriza o choca contra el muro en pleno salto).
            foreach (float turn in new[] { 0f, 50f, -50f })
            {
                var body = raft.Body;
                body.angularVelocity = Vector3.zero;
                var rotation = Quaternion.Euler(0f, raft.transform.eulerAngles.y + turn, 0f);
                body.rotation = rotation;
                raft.transform.rotation = rotation;
                yield return new WaitForFixedUpdate();

                falls = 0;
                int seatedBefore = raft.GetComponent<RaftSeats>().Seats.Count;
                meter.Set(meter.Max);
                foreach (var source in scripted)
                    source.Command.SuperHeld = true;
                float launchDeadline = Time.time + 2f;
                while (meter.IsFull && Time.time < launchDeadline)
                    yield return null;
                foreach (var source in scripted)
                    source.Command.SuperHeld = false;
                launchedAt = Time.time;
                Assert.IsFalse(meter.IsFull, $"{scene} se lanzó el Súper Pedo");

                yield return new WaitForSeconds(4f);
                int seatedAfter = raft.GetComponent<RaftSeats>().Seats.Count;
                Debug.Log($"PV86SUPER {scene} tripulacion={crewSet} giro={turn} caidas={falls} sentados={seatedBefore}->{seatedAfter}");
                Assert.AreEqual(0, falls, $"{scene} giro {turn}: nadie cae por su propio Súper Pedo");
                Assert.AreEqual(seatedBefore, seatedAfter, $"{scene} giro {turn}: todos siguen en su asiento");
                foreach (var avatar in level.Avatars)
                {
                    var seat = avatar.GetComponent<PlayerSeat>();
                    Assert.IsTrue(seat.IsSeated, $"{avatar.name} sentado");
                    Assert.Less((avatar.transform.position - raft.transform.position).magnitude, raft.Radius + 2f,
                        $"{avatar.name} sobre la balsa");
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator StrayAvatarReturnsToItsSeat()
        {
            yield return Load("N01_W1-1_FuentesZoo", CrewA);
            var raft = level.Raft;
            yield return new WaitForSeconds(1f);
            var avatar = level.Avatars[0];
            var fall = avatar.GetComponent<AvatarFall>();
            fall.Fall(Vector3.up);
            Assert.IsTrue(fall.IsOverboard);
            // Lanzado muy lejos (lo que antes hacía un empuje mal repartido): vuelve en ~1,5 s, sin esperar la reaparición.
            var far = raft.transform.position + raft.transform.right * 40f;
            var body = avatar.GetComponent<Rigidbody>();
            body.position = far;
            avatar.transform.position = far;
            body.velocity = Vector3.zero;
            float start = Time.time;
            while (fall.IsOverboard && Time.time - start < 3f)
            {
                body.position = far;
                avatar.transform.position = far;
                yield return null;
            }
            float took = Time.time - start;
            Debug.Log($"PV86STRAYTEST volvio en {took:F2} s (reaparicion normal {Services.Session.Difficulty.autoRespawnTime:F0} s)");
            Assert.IsFalse(fall.IsOverboard, "vuelve a la balsa");
            Assert.That(took, Is.InRange(1.3f, 2.5f));
            Assert.IsTrue(avatar.GetComponent<PlayerSeat>().IsSeated);
        }

        // PV-86 TAREA 7: la balsa colorida conserva sus colliders y su silueta; la decoración no choca ni da sombra.
        [UnityTest, Timeout(60000)]
        public IEnumerator RaftIsDressedWithoutChangingItsCollider()
        {
            yield return Load("N01_W1-1_FuentesZoo", CrewA);
            var raft = level.Raft;
            yield return null;
            var decor = raft.GetComponent<RaftDecor>();
            Assert.IsNotNull(decor, "la balsa lleva decoración");
            Assert.IsNotNull(decor.Root);
            Assert.Greater(decor.ChamberCount, 0, "tubos en franjas");
            Assert.IsEmpty(decor.Root.GetComponentsInChildren<Collider>(true), "la decoración no tiene colliders");
            foreach (var renderer in decor.Root.GetComponentsInChildren<Renderer>(true))
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode, renderer.name);
            var bounds = decor.Root.GetComponentsInChildren<Renderer>()[0].bounds;
            foreach (var renderer in decor.Root.GetComponentsInChildren<Renderer>())
                bounds.Encapsulate(renderer.bounds);
            var flat = bounds.extents;
            Debug.Log($"PV86DECOR renderers={decor.Root.GetComponentsInChildren<Renderer>().Length} tubos={decor.ChamberCount} tam={bounds.size}");
            Assert.LessOrEqual(Mathf.Max(flat.x, flat.z), raft.Radius, "no sobresale de la silueta");
            yield return new WaitForSeconds(1.5f);
            System.IO.Directory.CreateDirectory("Screenshots/PV-86");
            ScreenCapture.CaptureScreenshot("Screenshots/PV-86/PV-86-balsa-colorida.png");
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        private float launchedAt;

        private void CountFall(PlayerAvatar avatar)
        {
            falls++;
            var raft = level != null ? level.Raft : null;
            if (raft == null)
                return;
            var buoyancy = raft.GetComponent<RaftBuoyancy>();
            Debug.Log($"PV86SUPERFALL {avatar.name} t={Time.time - launchedAt:F2} escudo={raft.CrewShielded} " +
                $"aire={(buoyancy != null && buoyancy.IsAirborne)} pos={raft.Body.position} v={raft.Body.velocity} " +
                $"incl={Vector3.Angle(raft.transform.up, Vector3.up):F0}");
        }

        private IEnumerator Load(string scene, string[] crew)
        {
            var catalog = GameCatalog.Instance;
            Services.Session.ClearPlayers();
            Services.Session.RunMode = ProgressionRules.MODE_STORY;
            Services.Session.Difficulty = catalog.FindDifficulty("Normal");
            for (int i = 0; i < crew.Length; i++)
                Services.Session.AddPlayer(new PlayerSlot(i, catalog.playerPalette.Get(i), null, null)
                {
                    IsBot = true,
                    Character = catalog.FindCharacter(crew[i])
                });
            GameEvents.OnPlayerFell += CountFall;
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
            GameEvents.OnPlayerFell -= CountFall;
            Time.timeScale = 1f;
            if (level != null)
            {
                foreach (var avatar in level.Avatars)
                    if (avatar != null)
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
