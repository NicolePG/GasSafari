using System;
using GasSafari.Level;
using GasSafari.Online;
using NUnit.Framework;
using UnityEngine;

namespace GasSafari.Tests
{
    public sealed class OnlineStoryTests
    {
        [Test]
        public void HostStartsOnlyWhenAllConnectedPlayersHaveDistinctCharacters()
        {
            var roster = new OnlineRoster();
            Assert.IsTrue(roster.Add(0));
            Assert.IsTrue(roster.Add(23));
            Assert.IsFalse(roster.Add(23));
            Assert.IsFalse(roster.Select(99, 2, 5));
            Assert.IsTrue(roster.Select(0, 5, 5));
            Assert.IsFalse(roster.Select(23, 5, 5));
            Assert.IsFalse(roster.Select(23, 6, 5));
            Assert.IsFalse(roster.CanStart(5));
            Assert.IsTrue(roster.Select(23, 3, 5));
            Assert.IsTrue(roster.CanStart(5));
            CollectionAssert.AreEqual(new byte[] { 5, 3, 1, 2 }, roster.Lineup(5));
            Assert.That(roster.OwnerAt(2), Is.EqualTo(OnlineRoster.EmptyOwner));
        }

        [Test]
        public void AFormerGuestReleasesItsSeatAndCharacterForTheNextRound()
        {
            var roster = new OnlineRoster();
            roster.Add(0);
            roster.Add(17);
            roster.Add(24);
            roster.Select(0, 5, 5);
            roster.Select(17, 1, 5);
            roster.Select(24, 3, 5);
            roster.Remove(17);

            CollectionAssert.AreEqual(new byte[] { 5, 1, 3, 2 }, roster.Lineup(5));
            roster.Add(33);
            Assert.That(roster.SeatOf(33), Is.EqualTo(1));
            Assert.IsFalse(roster.CanStart(5));
            Assert.IsTrue(roster.Select(33, 1, 5));
            Assert.IsTrue(roster.CanStart(5));
        }

        [Test]
        public void OnlyTheReservedGuestCanResumeItsOriginalSeat()
        {
            var roster = new OnlineRoster();
            roster.Add(0);
            var ticket = Guid.NewGuid();
            Assert.That(roster.ApproveConnection(10, ticket, true, false), Is.True);
            Assert.That(roster.ConfirmConnection(10), Is.EqualTo(1));
            Assert.That(roster.Select(10, 3, 5), Is.True);

            Assert.That(roster.Disconnect(10, true), Is.EqualTo(1));
            Assert.That(roster.OwnerAt(1), Is.EqualTo(OnlineRoster.BotOwner));
            Assert.That(roster.CharacterAt(1), Is.EqualTo(3));
            Assert.That(roster.ApproveConnection(11, Guid.NewGuid(), false, true), Is.False);
            Assert.That(roster.ApproveConnection(11, ticket, false, false), Is.False);
            Assert.That(roster.ApproveConnection(12, ticket, false, true), Is.True);
            Assert.That(roster.ApproveConnection(13, ticket, false, true), Is.False);
            Assert.That(roster.OwnerAt(1), Is.EqualTo(OnlineRoster.BotOwner));
            roster.Disconnect(12, true);
            Assert.That(roster.ApproveConnection(13, ticket, false, true), Is.True);
            Assert.That(roster.ConfirmConnection(13), Is.EqualTo(1));
            Assert.That(roster.OwnerAt(1), Is.EqualTo(13));
            Assert.That(roster.CharacterAt(1), Is.EqualTo(3));
        }

        [Test]
        public void ReturningToTheRoomReleasesTheReservedSeatAndCharacter()
        {
            var roster = new OnlineRoster();
            roster.Add(0);
            var ticket = Guid.NewGuid();
            Assert.That(roster.ApproveConnection(10, ticket, true, false), Is.True);
            Assert.That(roster.ConfirmConnection(10), Is.EqualTo(1));
            roster.Select(10, 3, 5);
            roster.Disconnect(10, true);

            roster.ReleaseReservations();

            Assert.That(roster.OwnerAt(1), Is.EqualTo(OnlineRoster.EmptyOwner));
            Assert.That(roster.CharacterAt(1), Is.Zero);
            Assert.That(roster.ApproveConnection(12, ticket, false, true), Is.False);
            Assert.That(roster.ApproveConnection(12, ticket, true, false), Is.True);
            Assert.That(roster.ConfirmConnection(12), Is.EqualTo(1));
        }

        [Test]
        public void ResultsRoundTripPreservesSharedScoreAwardsAndReplay()
        {
            var source = new LevelResults { Time = 212.5f, Stars = 2, Mangos = 1, MangoTotal = 3,
                Beans = 17, FirstTime = true, RaftSunk = true };
            source.Awards.Add(new AwardResult { Id = "sync", Player = 1, Positive = true, Value = 3 });
            source.Replay = new ReplayClip(new[] { Vector3.zero, Vector3.right },
                new[] { Quaternion.identity, Quaternion.Euler(0f, 45f, 0f) }, 1, 2);
            string json = JsonUtility.ToJson(new OnlineResultsSnapshot(source));
            var copy = JsonUtility.FromJson<OnlineResultsSnapshot>(json).ToResults();

            Assert.That(copy.Time, Is.EqualTo(source.Time));
            Assert.That(copy.Stars, Is.EqualTo(source.Stars));
            Assert.That(copy.Mangos, Is.EqualTo(source.Mangos));
            Assert.That(copy.MangoTotal, Is.EqualTo(source.MangoTotal));
            Assert.That(copy.Beans, Is.EqualTo(source.Beans));
            Assert.IsTrue(copy.FirstTime);
            Assert.IsTrue(copy.RaftSunk);
            CollectionAssert.AreEqual(source.Awards, copy.Awards);
            Assert.That(copy.Replay.Culprit, Is.EqualTo(1));
            Assert.That(copy.Replay.Severity, Is.EqualTo(2));
            CollectionAssert.AreEqual(source.Replay.Positions, copy.Replay.Positions);
            Assert.That(Quaternion.Angle(source.Replay.Rotations[1], copy.Replay.Rotations[1]), Is.LessThan(0.05f));
        }
    }
}
