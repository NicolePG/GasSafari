using GasSafari.Characters;
using GasSafari.Input;
using GasSafari.Level;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;

namespace GasSafari.Tests
{
    // PV-83: lógica del tutorial guiado por pasos (qué cuenta como empujar, inactividad, ayudas, tecla real).
    public class TutorialGuideTests
    {
        [Test]
        public void Step1_AcceptsTapAndKeyboardDriveBlast()
        {
            Assert.IsTrue(TutorialGuide.CountsAsPush(TutorialCondition.Puff, FartType.Puff));
            Assert.IsTrue(TutorialGuide.CountsAsPush(TutorialCondition.Puff, FartType.Blast), "W/↑ en teclado es una ráfaga");
            Assert.IsFalse(TutorialGuide.CountsAsPush(TutorialCondition.Puff, FartType.Charged));
            Assert.IsFalse(TutorialGuide.CountsAsPush(TutorialCondition.Blast, FartType.Puff), "solo el paso 1 se cumple con un pedo suelto");
        }

        [Test]
        public void StepCount_AddsTheFinalGoalStep()
        {
            Assert.AreEqual(11, TutorialGuide.StepCount(10));
        }

        [Test]
        public void Hints_ExplainSyncAndTheCrew()
        {
            Assert.AreEqual("tutorial.sync_hint", TutorialGuide.HintKey(TutorialCondition.Sync, 1, 3));
            Assert.AreEqual("tutorial.crew.bots", TutorialGuide.HintKey(TutorialCondition.Puff, 1, 1));
            Assert.AreEqual("tutorial.crew.humans", TutorialGuide.HintKey(TutorialCondition.Puff, 2, 0));
            Assert.AreEqual("tutorial.crew.humans", TutorialGuide.CrewHintKey(3, 1));
            Assert.IsNull(TutorialGuide.HintKey(TutorialCondition.Puff, 1, 0), "un humano solo: sin ayuda de equipo");
        }

        [Test]
        public void HasInput_SeesHeldButtonsSticksAndNewPresses()
        {
            var idle = new PlayerCommand();
            Assert.IsFalse(TutorialGuide.HasInput(idle, idle));
            Assert.IsTrue(TutorialGuide.HasInput(new PlayerCommand { Swim = Vector2.up }, idle), "W/↑");
            Assert.IsTrue(TutorialGuide.HasInput(new PlayerCommand { SeatMove = -1f }, idle));
            Assert.IsTrue(TutorialGuide.HasInput(new PlayerCommand { FartHeld = true }, idle));
            Assert.IsTrue(TutorialGuide.HasInput(new PlayerCommand { FartPresses = 1 }, idle), "toque entre dos frames");
            Assert.IsFalse(TutorialGuide.HasInput(new PlayerCommand { FartPresses = 1 }, new PlayerCommand { FartPresses = 1 }));
            Assert.IsFalse(TutorialGuide.HasInput(new PlayerCommand { Aim = 0.1f }, idle), "zona muerta del stick");
        }

        [Test]
        public void IdleTimer_FiresAfterFourSecondsAndResetsOnInput()
        {
            var timer = new TutorialIdleTimer();
            for (int i = 0; i < 15; i++)
                Assert.IsFalse(timer.Tick(0.25f, false));
            Assert.IsTrue(timer.Tick(0.25f, false), "4 s sin entrada");
            Assert.IsFalse(timer.Tick(0.25f, true), "cualquier entrada lo reinicia");
            timer.Tick(3f, false);
            timer.Reset();
            Assert.AreEqual(0f, timer.Seconds);
        }

        [Test]
        public void KeyboardGlyphs_ShowTheKeysThatReallyMoveTheRaft()
        {
            Assert.AreEqual("W / ↑", InputGlyphs.Label(TutorialAction.Fart, InputDeviceKind.Keyboard));
            CollectionAssert.AreEqual(new[] { "keyboard_w", "/", "keyboard_up" }, InputGlyphs.Icons(TutorialAction.Fart, InputDeviceKind.Keyboard));
            CollectionAssert.Contains(InputGlyphs.Icons(TutorialAction.SeatMove, InputDeviceKind.Keyboard), "keyboard_left");
            Assert.AreEqual("RT", InputGlyphs.Label(TutorialAction.Fart, InputDeviceKind.Xbox));
            Assert.AreEqual("W", InputGlyphs.KeyCap("keyboard_w"));
            Assert.AreEqual("↑", InputGlyphs.KeyCap("keyboard_up"));
            Assert.IsNull(InputGlyphs.KeyCap("/"));
        }
    }
}
