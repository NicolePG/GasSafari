using System.Collections;
using System.IO;
using System.Reflection;
using GasSafari.Core;
using GasSafari.Online;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    // PV-83: capturas de la sala online (entrada, unirse, invitado y anfitrión) en Screenshots/PV-83. Sin red: la vista de
    // sala se abre con un código de prueba; la captura del anfitrión aplica su texto al mismo panel. Explícita.
    [Explicit]
    public class OnlineRoomCaptureTests : MenuTestBase
    {
        private const string OUT = "Screenshots/PV-83";

        [UnityTest, Timeout(120000)]
        public IEnumerator Room_CaptureEachRole()
        {
            Directory.CreateDirectory(OUT);
            var cameraObject = Camera.main != null ? null : new GameObject("CaptureCamera") { tag = "MainCamera" };
            if (cameraObject != null)
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.1f, 0.28f, 0.35f);
            }
            App.Push<PlayTypeScreen>();
            var type = App.Get<PlayTypeScreen>();
            yield return null;
            type.CreateButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            var screen = (OnlineRoomScreen)App.Top;
            var guide = screen.transform.Find("Guide").GetComponent<LocalizedText>();
            Assert.AreEqual(OnlineRoomGuide.EntryKey, guide.Key);
            yield return TutorialCaptureTests.Capture("sala_entrada", 1920, 1080, OUT);

            App.Back();
            type.JoinButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            screen = (OnlineRoomScreen)App.Top;
            guide = screen.transform.Find("Guide").GetComponent<LocalizedText>();
            Assert.AreEqual(OnlineRoomGuide.JoinKey, guide.Key);
            yield return TutorialCaptureTests.Capture("sala_unirse", 1920, 1080, OUT);

            var session = NetSession.GetOrCreate();
            var code = typeof(NetSession).GetField("trialRoomCode", BindingFlags.Instance | BindingFlags.NonPublic);
            var refresh = typeof(OnlineRoomScreen).GetMethod("Refresh", BindingFlags.Instance | BindingFlags.NonPublic);
            code.SetValue(session, "GS7K2Q");
            refresh.Invoke(screen, null);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(OnlineRoomGuide.GuestKey, guide.Key);
            yield return TutorialCaptureTests.Capture("sala_invitado", 1920, 1080, OUT);
            yield return TutorialCaptureTests.Capture("sala_invitado_16x10", 1920, 1200, OUT);

            guide.SetKey(OnlineRoomGuide.HostKey, 2, 4);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return TutorialCaptureTests.Capture("sala_anfitrion", 1920, 1080, OUT);
            yield return TutorialCaptureTests.Capture("sala_anfitrion_16x10", 1920, 1200, OUT);
            Localization.Set(Localization.ENGLISH);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return TutorialCaptureTests.Capture("sala_anfitrion_en", 1920, 1080, OUT);
            Localization.Set(Localization.SPANISH);

            code.SetValue(session, null);
            refresh.Invoke(screen, null);
            App.Back();
            if (cameraObject != null)
                Object.Destroy(cameraObject);
            yield return null;
        }
    }
}
