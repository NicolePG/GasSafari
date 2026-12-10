using System.Collections;
using System.Linq;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // PV-86 TAREA 4: cartel «¡Perdiste!» solo cuando nadie está a bordo ni puede volver; nunca por una caída normal.
    public sealed class DefeatTests
    {
        private const string Scene = "N01_W1-1_FuentesZoo";
        private static readonly string[] Crew = { "Alex", "Marty" };
        private bool loaded;

        [UnityTest, Timeout(180000)]
        public IEnumerator NobodyCanReturn_ShowsDefeatAndReturnsToMenu()
        {
            yield return Load(2);
            var level = LevelManager.Current;
            Assert.IsNotNull(level.Defeat, "el nivel vigila la derrota");
            int returned = 0;
            level.Defeat.ReturnToMenu = () => returned++;
            yield return new WaitForSeconds(0.6f);
            // Todos al agua y sin forma de volver (sin reaparición ni bots que los suban).
            foreach (var avatar in level.Avatars)
                avatar.GetComponent<Bots.BotBrain>().enabled = false;
            for (int tries = 0; tries < 60 && level.Avatars.Any(x => !x.GetComponent<AvatarFall>().IsOverboard); tries++)
            {
                foreach (var avatar in level.Avatars)
                    avatar.GetComponent<AvatarFall>().Fall(Vector3.up * 2f + avatar.transform.right * 2f);
                yield return null;
            }
            var raftCenter = level.Raft.Body.position;
            foreach (var avatar in level.Avatars)
            {
                Assert.IsTrue(avatar.GetComponent<AvatarFall>().IsOverboard, $"{avatar.name} al agua");
                avatar.GetComponent<AvatarFall>().enabled = false;
                // Lejos de la balsa: nadie cae sobre la cubierta ni la balsa lo recoge al pasar.
                var away = avatar.transform.position - raftCenter;
                away.y = 0f;
                var body = avatar.GetComponent<Rigidbody>();
                body.isKinematic = true;
                body.position = raftCenter + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right) * 9f + Vector3.down * 3f;
                var swim = avatar.GetComponent<AvatarSwim>();
                if (swim != null)
                    swim.enabled = false;
            }
            float start = Time.time;
            for (int i = 0; i < 8 && !level.Defeat.IsDefeated; i++)
            {
                yield return new WaitForSeconds(1f);
                var falls = Object.FindObjectsByType<AvatarFall>(FindObjectsSortMode.None);
                Debug.Log($"PV86DEFEATDBG t={Time.time - start:F1} estado={level.State} pausa={level.IsPaused} varado={level.Defeat.StrandedSeconds:F1} " +
                    $"puede={level.Defeat.CanStillPlay()} reaparece={level.Checkpoints.IsRaftRespawning(level.Raft)} " +
                    string.Join(",", falls.Select(f => $"{f.name}:{f.isActiveAndEnabled}/{f.IsOverboard}/{f.TimeOverboard:F1}")));
            }
            yield return Wait(() => level.Defeat.IsDefeated, 4f);
            Assert.IsTrue(level.Defeat.IsDefeated, "se pierde sin nadie a bordo ni reaparición");
            float took = Time.time - start;
            Debug.Log($"PV86DEFEAT prueba: derrota a los {took:F1} s");
            Assert.That(took, Is.InRange(DefeatWatch.SecondsToLose - 0.5f, DefeatWatch.SecondsToLose + 2f), "unos 5 s");
            yield return null;
            yield return null;
            var screen = Object.FindFirstObjectByType<DefeatScreen>();
            Assert.IsTrue(screen.IsVisible, "cartel visible");
            var texts = screen.GetComponentsInChildren<TMP_Text>().Select(x => x.text).ToArray();
            Assert.IsTrue(texts.Any(x => x.Contains("¡Perdiste!")), "título grande");
            Assert.IsTrue(texts.Any(x => x.Contains("Volver al menú")), "botón visible");
            Assert.IsTrue(texts.Any(x => x.Contains("Volviendo al menú en")), "cuenta atrás");
            yield return new WaitForSecondsRealtime(DefeatScreen.AutoSeconds + 1.6f);
            Assert.AreEqual(1, returned, "vuelve al menú solo (6 s, +1 s el anfitrión en línea)");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator NormalFallsWithRespawn_DoNotLose()
        {
            yield return Load(2);
            var level = LevelManager.Current;
            int returned = 0;
            level.Defeat.ReturnToMenu = () => returned++;
            yield return new WaitForSeconds(0.6f);
            foreach (var avatar in level.Avatars)
            {
                avatar.GetComponent<Bots.BotBrain>().enabled = false;
                avatar.GetComponent<AvatarFall>().Fall(Vector3.up * 2f + avatar.transform.right * 2f);
            }
            float respawn = Services.Session.Difficulty.autoRespawnTime;
            yield return new WaitForSeconds(respawn + 3f);
            Assert.IsFalse(level.Defeat.IsDefeated, "la caída con reaparición pendiente no es derrota");
            Assert.IsTrue(level.Avatars.Any(x => !x.GetComponent<AvatarFall>().IsOverboard), "reaparecieron");
            Assert.IsFalse(Object.FindFirstObjectByType<DefeatScreen>().IsVisible);
            Assert.AreEqual(0, returned);
        }

        private IEnumerator Load(int bots)
        {
#if UNITY_EDITOR
            Services.Session.ClearPlayers();
            for (int i = 0; i < bots; i++)
                Services.Session.AddPlayer(new PlayerSlot(i, Color.white, null, null)
                {
                    IsBot = true,
                    Character = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>($"Assets/_Project/Data/Characters/{Crew[i]}.asset")
                });
            GameplayControlHints.ResetSession();
            Services.Session.ModeId = Services.Session.RunMode = ProgressionRules.MODE_STORY;
            loaded = true;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                $"Assets/_Project/Scenes/Juego/Niveles/{Scene}.unity", new LoadSceneParameters(LoadSceneMode.Additive));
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

        private static IEnumerator Wait(System.Func<bool> ready, float seconds)
        {
            float deadline = Time.time + seconds;
            while (!ready() && Time.time < deadline)
                yield return null;
        }

        [UnityTearDown]
        public IEnumerator Leave()
        {
            Time.timeScale = 1f;
            var level = LevelManager.Current;
            if (level != null)
            {
                foreach (var avatar in level.Avatars)
                    if (avatar != null)
                        Object.Destroy(avatar.gameObject);
                if (level.Raft != null)
                    Object.Destroy(level.Raft.gameObject);
            }
            if (loaded && SceneManager.GetSceneByName(Scene).isLoaded)
                yield return SceneManager.UnloadSceneAsync(Scene);
            loaded = false;
            Services.Session.ClearPlayers();
            yield return null;
        }
    }
}
