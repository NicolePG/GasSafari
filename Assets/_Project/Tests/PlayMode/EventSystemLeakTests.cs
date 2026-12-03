using System.Collections;
using GasSafari.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // M9-06: la QA del 2 de diciembre vio un aviso de EventSystem duplicado al cargar W1-1 de forma aditiva en la prueba
    // combinada. PartyHud y TeamRaceHud crean un EventSystem en la escena activa si no hay ninguno. Esta prueba comprueba que
    // un minijuego no lo deja vivo al descargarse y que W1-1 aditivo queda después con uno solo. JuiceEffectsTests comprueba
    // lo mismo con el menú.
    public class EventSystemLeakTests
    {
        private Scene level;

        [UnityTest]
        public IEnumerator PartyHud_LeavesNoEventSystem_AndW1_1LoadsWithExactlyOne([Values("coconut", "bubble")] string party)
        {
            var rig = new PartyTestRig();
            yield return rig.SetUp(party, 4, null);
            Assert.GreaterOrEqual(ActiveEventSystems(), 1, "el minijuego tiene EventSystem");
            yield return rig.TearDown();
            yield return null;
            Assert.AreEqual(0, ActiveEventSystems(), "al descargar el minijuego no queda ningún EventSystem");

            var data = GameCatalog.Instance.FindLevel("W1-1");
            yield return SceneManager.LoadSceneAsync(data.sceneName, LoadSceneMode.Additive);
            level = SceneManager.GetSceneByName(data.sceneName);
            yield return null;
            Assert.AreEqual(1, ActiveEventSystems(), "W1-1 aditivo tiene un solo EventSystem activo");
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            if (level.IsValid() && level.isLoaded)
                yield return SceneManager.UnloadSceneAsync(level);
        }

        internal static int ActiveEventSystems()
        {
            int count = 0;
            foreach (var system in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
                if (system.isActiveAndEnabled)
                    count++;
            return count;
        }
    }
}
