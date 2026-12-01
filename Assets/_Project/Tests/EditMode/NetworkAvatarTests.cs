using GasSafari.Characters;
using GasSafari.Input;
using GasSafari.Online;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Tests
{
    public sealed class NetworkAvatarTests
    {
        private sealed class Source : IPlayerCommandSource
        {
            public PlayerCommand Current { get; set; }
        }

        [TestCase(0f)]
        [TestCase(179.3f)]
        [TestCase(359.999f)]
        [TestCase(-2f)]
        public void SeatAngleRoundTripsAcrossZero(float angle)
        {
            var decoded = NetworkAvatarState.DecodeAngle(NetworkAvatarState.EncodeAngle(angle));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(angle, decoded)), Is.LessThan(0.003f));
        }

        [TestCase(-1f, 0)]
        [TestCase(0f, 0)]
        [TestCase(0.5f, 128)]
        [TestCase(1f, 255)]
        [TestCase(10f, 255)]
        public void GasQuantizesAndClamps(float gas, int expected)
        {
            Assert.That(NetworkAvatarState.EncodeFraction(gas), Is.EqualTo(expected));
        }

        [TestCase(false, false, false, 19)]
        [TestCase(true, true, true, 24)]
        [TestCase(true, false, false, 20)]
        public void SeatedStateRoundTrips(bool charging, bool blasting, bool hopping, int length)
        {
            var original = new NetworkAvatarState
            {
                Generation = 5,
                Owner = 21,
                Character = 3,
                Edge = 5050,
                Movement = -100,
                Aim = 95,
                Gas = 132,
                Flags = NetworkAvatarState.PackFlags(AvatarState.Grabbing, true, blasting, charging, hopping),
                Charge = charging ? (byte)84 : (byte)0,
                Hop = hopping ? 0.6f : 0f
            };
            var copy = RoundTrip(original, length);
            Assert.That(copy.State, Is.EqualTo(AvatarState.Grabbing));
            Assert.That(copy.IsBlasting, Is.EqualTo(blasting));
            Assert.That(copy.IsCharging, Is.EqualTo(charging));
            Assert.That(copy.IsSeated, Is.True);
        }

        [Test]
        public void OffboardStateIncludesWorldPose()
        {
            var state = new NetworkAvatarState
            {
                Character = 1,
                Flags = NetworkAvatarState.PackFlags(AvatarState.Swimming, false, false, false),
                OutsidePosition = new Vector3(3f, 0.1f, 8f),
                OutsideYaw = NetworkAvatarState.EncodeAngle(120f)
            };
            var copy = RoundTrip(state, 33);
            Assert.That(copy.IsSeated, Is.False);
            Assert.That(copy.State, Is.EqualTo(AvatarState.Swimming));
        }

        [Test]
        public void FreeSeatSendsItsGeneration()
        {
            var copy = RoundTrip(new NetworkAvatarState { Generation = 9 }, 5);
            Assert.That(copy.Occupied, Is.False);
            Assert.That(copy.Generation, Is.EqualTo(9u));
        }

        [Test]
        public void JoiningRebasesOldPressesAndPreservesNewPressesAfterWrap()
        {
            var source = new Source
            {
                Current = new PlayerCommand { FartPresses = 255, AbilityPresses = 40, JumpPresses = 255 }
            };
            var input = new NetworkCommandInput(source);
            Assert.That(input.Current.FartPresses + input.Current.AbilityPresses + input.Current.JumpPresses, Is.Zero);

            source.Current = new PlayerCommand
            {
                FartPresses = 1, AbilityPresses = 41, JumpPresses = 0, FartHeld = true, Aim = 0.5f
            };
            Assert.That(input.Current.FartPresses, Is.EqualTo(2));
            Assert.That(input.Current.AbilityPresses, Is.EqualTo(1));
            Assert.That(input.Current.JumpPresses, Is.EqualTo(1));
            Assert.That(input.Current.FartHeld, Is.True);
            Assert.That(input.Current.Aim, Is.EqualTo(0.5f));
        }

        [Test]
        public void SwitchingToAReplacementSourceKeepsExistingPresses()
        {
            var source = new Source { Current = new PlayerCommand { FartPresses = 5, AbilityPresses = 1 } };
            var previous = new PlayerCommand { FartPresses = 255, AbilityPresses = 7, JumpPresses = 2 };
            var input = new NetworkCommandInput(source, previous);
            Assert.That(input.Current.FartPresses, Is.EqualTo(255));
            Assert.That(input.Current.AbilityPresses, Is.EqualTo(7));
            Assert.That(input.Current.JumpPresses, Is.EqualTo(2));
            source.Current = new PlayerCommand { FartPresses = 6, AbilityPresses = 1, JumpPresses = 3 };
            Assert.That(input.Current.FartPresses, Is.Zero);
            Assert.That(input.Current.AbilityPresses, Is.EqualTo(7));
            Assert.That(input.Current.JumpPresses, Is.EqualTo(5));
        }

        private static NetworkAvatarState RoundTrip(NetworkAvatarState original, int expectedLength)
        {
            using (var writer = new FastBufferWriter(64, Allocator.Temp))
            {
                writer.WriteNetworkSerializable(original);
                Assert.That(writer.Length, Is.EqualTo(expectedLength));
                using (var reader = new FastBufferReader(writer, Allocator.Temp))
                {
                    reader.ReadNetworkSerializable(out NetworkAvatarState copy);
                    Assert.That(copy.Equals(original), Is.True);
                    return copy;
                }
            }
        }
    }
}
