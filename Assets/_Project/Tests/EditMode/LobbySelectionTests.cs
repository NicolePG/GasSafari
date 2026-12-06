using GasSafari.UI;
using NUnit.Framework;
using Readiness = GasSafari.UI.LobbySelection.Readiness;
using Seat = GasSafari.UI.LobbySelection.Seat;

namespace GasSafari.Tests
{
    public class LobbySelectionTests
    {
        [TestCase(Seat.Empty, Seat.Empty, Readiness.NoHumans)]
        [TestCase(Seat.Bot, Seat.Bot, Readiness.NoHumans)]
        [TestCase(Seat.Choosing, Seat.Empty, Readiness.Choosing)]
        [TestCase(Seat.Ready, Seat.Choosing, Readiness.WaitingForOthers)]
        [TestCase(Seat.Ready, Seat.Empty, Readiness.Ready)]
        [TestCase(Seat.Ready, Seat.Ready, Readiness.Ready)]
        [TestCase(Seat.Ready, Seat.Partner, Readiness.Ready)]
        public void ReadinessRequiresAtLeastOneHumanAndEveryHumanConfirmed(Seat first, Seat second, Readiness expected)
        {
            Assert.AreEqual(expected, LobbySelection.Evaluate(new[] { first, second, Seat.Bot, Seat.Empty }));
        }

        [Test]
        public void FillVacanciesPreservesHumansAndExistingBots()
        {
            var seats = new[] { Seat.Ready, Seat.Empty, Seat.Choosing, Seat.Bot };
            LobbySelection.FillVacancies(seats, seat => seats[seat] = Seat.Bot);
            CollectionAssert.AreEqual(new[] { Seat.Ready, Seat.Bot, Seat.Choosing, Seat.Bot }, seats);
        }
    }
}
