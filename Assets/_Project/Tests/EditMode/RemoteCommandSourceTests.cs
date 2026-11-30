using GasSafari.Input;
using GasSafari.Online;
using NUnit.Framework;
using UnityEngine;

namespace GasSafari.Tests
{
    public class RemoteCommandSourceTests
    {
        [Test]
        public void SkippedPacketKeepsPressesAndLatePacketsDoNotRollBackInput()
        {
            var source = new RemoteCommandSource();
            Assert.That(source.Accept(10, new PlayerCommand { FartPresses = 255 }, 1, 0), Is.True);
            byte previous = source.Current.FartPresses;

            Assert.That(source.Accept(12, new PlayerCommand { FartPresses = 1, FartHeld = true }, 1.1, 0), Is.True);
            Assert.That(source.Accept(11, default, 1.2, 0), Is.False);
            Assert.That(source.Accept(12, default, 1.2, 0), Is.False);
            Assert.That(PlayerCommand.NewPresses(source.Current.FartPresses, previous), Is.EqualTo(2));
            Assert.That(source.Current.FartHeld, Is.True);
        }

        [Test]
        public void SequenceWrapIsAcceptedAndInputTimeUsesHalfRtt()
        {
            var source = new RemoteCommandSource();
            Assert.That(source.Accept(uint.MaxValue, default, 10, 0), Is.True);
            Assert.That(source.Accept(0, default, 11, 0.15), Is.True);
            Assert.That(source.Accept(uint.MaxValue, default, 12, 0), Is.False);
            Assert.That(source.EstimatedInputTime, Is.EqualTo(10.925).Within(0.0001));
        }

        [Test]
        public void TimeoutClearsHeldInputWithoutCreatingPresses()
        {
            var source = new RemoteCommandSource();
            var command = new PlayerCommand
            {
                FartHeld = true, SuperHeld = true, Aim = 1f, FartPresses = 5,
                AbilityPresses = 2, JumpPresses = 9, Ping = PingType.Now
            };
            source.Accept(1, command, 4, 0);
            source.Expire(4.49);
            Assert.That(source.Current.FartHeld, Is.True);
            source.Expire(4.5);
            Assert.That(source.Current.FartHeld || source.Current.SuperHeld, Is.False);
            Assert.That(source.Current.Ping, Is.EqualTo(PingType.None));
            Assert.That(source.Current.Aim, Is.Zero);
            Assert.That(source.Current.FartPresses, Is.EqualTo(5));
            Assert.That(source.Current.AbilityPresses, Is.EqualTo(2));
            Assert.That(source.Current.JumpPresses, Is.EqualTo(9));
            Assert.That(source.Accept(2, command, 4.6, 0), Is.True);
            Assert.That(source.Current.FartHeld, Is.True);
        }

        [Test]
        public void InvalidAxesAndSystemPingAreSanitized()
        {
            var source = new RemoteCommandSource();
            source.Accept(0, new PlayerCommand
            {
                Aim = float.NaN, SeatMove = 5f, Swim = new Vector2(float.PositiveInfinity, -3f), Ping = PingType.NoGas
            }, 0, 0);

            Assert.That(source.Current.Aim, Is.Zero);
            Assert.That(source.Current.SeatMove, Is.EqualTo(1f));
            Assert.That(source.Current.Swim, Is.EqualTo(Vector2.down));
            Assert.That(source.Current.Ping, Is.EqualTo(PingType.None));
        }
    }
}
