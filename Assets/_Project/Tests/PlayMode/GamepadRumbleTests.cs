using System.Collections;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Progression;
using GasSafari.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public class GamepadRumbleTests : InputTestFixture
    {
        public class RecordingGamepad : Gamepad
        {
            public Vector2 Motors { get; private set; }

            public override void SetMotorSpeeds(float lowFrequency, float highFrequency)
            {
                base.SetMotorSpeeds(lowFrequency, highFrequency);
                Motors = new Vector2(lowFrequency, highFrequency);
            }
        }

        private GameObject rumbleRoot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.RegisterLayout<RecordingGamepad>();
            Services.Session.ClearPlayers();
        }

        public override void TearDown()
        {
            if (rumbleRoot != null)
            {
                rumbleRoot.SetActive(false);
                Object.Destroy(rumbleRoot);
            }
            Services.InputHub.DisableJoining();
            var players = Services.Session.Players;
            for (int i = players.Count - 1; i >= 0; i--)
                if (players[i].Input != null)
                    Object.Destroy(players[i].Input.gameObject);
            Services.Session.ClearPlayers();
            GameSettings.Apply(Services.Progression.Data.settings);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator SendsScaledPulsesOnlyToThePairedPadAndStopsWhenDisabled()
        {
            var pad = InputSystem.AddDevice<RecordingGamepad>();
            var spectator = InputSystem.AddDevice<RecordingGamepad>();
            Services.InputHub.EnableJoining();
            Press(pad.buttonSouth);
            yield return null;
            Release(pad.buttonSouth);
            Services.InputHub.DisableJoining();
            Assert.AreEqual(1, Services.Session.Players.Count);
            var player = Services.Session.Players[0];
            rumbleRoot = new GameObject("RumbleTest");
            var rumble = rumbleRoot.AddComponent<GamepadRumble>();

            var settings = new SaveData.SettingsRecord { vibrationIntensity = 0.5f };
            GameSettings.Apply(settings);
            rumble.Impact(player, 1f);
            Assert.AreEqual(Vector2.zero, pad.Motors);
            rumble.Impact(player, 12f);
            Assert.That(pad.Motors.x, Is.EqualTo(0.35f).Within(0.001f));
            rumble.SuperFart(player);
            Assert.That(pad.Motors.x, Is.EqualTo(0.45f).Within(0.001f));
            rumble.Burst(player);
            Assert.That(pad.Motors.x, Is.EqualTo(0.45f).Within(0.001f));
            Assert.AreEqual(Vector2.zero, spectator.Motors);

            settings.vibration = false;
            GameSettings.Apply(settings);
            yield return null;
            Assert.AreEqual(Vector2.zero, pad.Motors);
            rumble.SuperFart(player);
            Assert.AreEqual(Vector2.zero, pad.Motors);

            settings.vibration = true;
            GameSettings.Apply(settings);
            rumble.Burst(player);
            Assert.That(pad.Motors.y, Is.EqualTo(0.19f).Within(0.001f));
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(Vector2.zero, pad.Motors);
        }
    }
}
