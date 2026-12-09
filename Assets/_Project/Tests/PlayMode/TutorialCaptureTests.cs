using System.Collections;
using System.IO;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // PV-83: capturas del T-0 en cada paso (es 16:9, más 16:10 y en para comprobar el encuadre). Se guardan en
    // Screenshots/PV-83 (ignorada por Git). Explícita: solo se corre a mano.
    [Explicit]
    public class TutorialCaptureTests
    {
        private const string SCENE = "N00_T0_PiscinaZoo";
        private const string OUT = "Screenshots/PV-83";

        [UnityTest, Timeout(300000)]
        public IEnumerator T0_CaptureEveryStep()
        {
#if UNITY_EDITOR
            Directory.CreateDirectory(OUT);
            Services.Session.ClearPlayers();
            var alex = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>("Assets/_Project/Data/Characters/Alex.asset");
            var marty = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>("Assets/_Project/Data/Characters/Marty.asset");
            Services.Session.AddPlayer(new PlayerSlot(0, new Color(1f, 0.8f, 0.2f), null, null) { Character = alex });
            Services.Session.AddPlayer(new PlayerSlot(1, new Color(0.3f, 0.7f, 1f), null, null) { Character = marty, IsBot = true });
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                $"Assets/_Project/Scenes/Juego/Niveles/{SCENE}.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            yield return op;
            yield return new WaitForSeconds(4.5f);

            var director = Object.FindFirstObjectByType<TutorialDirector>();
            var card = director.Card;
            var players = Services.Session.Players;
            int count = TutorialGuide.StepCount(director.Lessons.Count);
            for (int i = 0; i < director.Lessons.Count; i++)
            {
                var step = director.Lessons[i].Step;
                card.Show(step, players, i + 1, count, TutorialGuide.HintKey(step.condition, 1, 1));
                yield return new WaitForSecondsRealtime(0.5f);
                if (step.condition == TutorialCondition.Sync)
                {
                    GameEvents.RaiseSync(2, 2f);
                    yield return new WaitForSecondsRealtime(0.15f);
                }
                yield return Capture($"es_16x9_paso{i + 1:00}", 1920, 1080);
                if (i == 0 || step.condition == TutorialCondition.Sync)
                    yield return Capture($"es_16x10_paso{i + 1:00}", 1920, 1200);
            }

            card.Show(director.Lessons[0].Step, players, 1, count, TutorialGuide.HintKey(TutorialCondition.Puff, 1, 1));
            yield return new WaitForSecondsRealtime(0.4f);
            card.SetIdle(true);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("es_16x9_inactivo", 1920, 1080);
            card.Celebrate();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("es_16x9_bien", 1920, 1080);
            yield return new WaitForSecondsRealtime(1f);
            card.Show(null, players, count, count, TutorialGuide.CrewHintKey(1, 1));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture($"es_16x9_paso{count:00}_meta", 1920, 1080);

            Localization.Set(Localization.ENGLISH);
            card.Show(director.Lessons[0].Step, players, 1, count, TutorialGuide.HintKey(TutorialCondition.Puff, 1, 1));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("en_16x9_paso01", 1920, 1080);
            Localization.Set(Localization.SPANISH);

            var manager = LevelManager.Current;
            foreach (var avatar in manager.Avatars)
                Object.Destroy(avatar.gameObject);
            Object.Destroy(manager.Raft.gameObject);
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByName(SCENE));
            Services.Session.ClearPlayers();
#else
            yield break;
#endif
        }

        // Los canvas superpuestos pasan a "cámara" un momento para dibujarse en una textura del tamaño pedido.
        internal static IEnumerator Capture(string name, int width, int height, string folder = OUT)
        {
            var camera = Camera.main;
            var target = new RenderTexture(width, height, 24);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var changed = new System.Collections.Generic.List<Canvas>();
            foreach (var canvas in canvases)
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.15f + 0.0001f * (100 - canvas.sortingOrder);
                changed.Add(canvas);
            }
            camera.targetTexture = target;
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            camera.targetTexture = null;
            foreach (var canvas in changed)
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(texture);
            target.Release();
            Object.Destroy(target);
        }
    }
}
