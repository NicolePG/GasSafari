using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Modes;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;

namespace GasSafari.Tests
{
    // M8-06: reparto de cupos online por equipos, copia de la serie en el invitado y textos de la sala.
    public sealed class OnlineTeamRaceTests
    {
        [SetUp]
        public void ResetSeries() => TeamRaceSeries.Reset();

        [TearDown]
        public void Cleanup() => TeamRaceSeries.Reset();

        [Test]
        public void RoomPutsHumansOnAlternateTeamsInSeatOrder()
        {
            TeamRaceSeries.AutoAssignSeats(new[] { true, false, true, true });
            Assert.AreEqual(TeamRaceMode.BLUE, TeamRaceSeries.TeamOf(0));
            Assert.AreEqual(TeamRaceMode.ORANGE, TeamRaceSeries.TeamOf(2));
            Assert.AreEqual(TeamRaceMode.BLUE, TeamRaceSeries.TeamOf(3));
        }

        [Test]
        public void SwitchingTeamRespectsTwoAnimalsPerRaft()
        {
            var humans = new[] { true, true, true, true };
            TeamRaceSeries.AutoAssignSeats(humans);
            Assert.IsFalse(TeamRaceSeries.TrySwitchSeat(0, humans), "Naranja ya tiene 2 humanos.");
            Assert.AreEqual(TeamRaceMode.BLUE, TeamRaceSeries.TeamOf(0));

            humans[3] = false;
            Assert.IsTrue(TeamRaceSeries.TrySwitchSeat(2, humans));
            Assert.AreEqual(TeamRaceMode.ORANGE, TeamRaceSeries.TeamOf(2));
            Assert.IsFalse(TeamRaceSeries.TrySwitchSeat(0, humans), "Naranja tendría 3 humanos.");
            Assert.IsFalse(TeamRaceSeries.TrySwitchSeat(3, humans), "Un cupo de bot no cambia de equipo.");
        }

        [Test]
        public void SplitFillsBothRaftsWithTwoSeatsAndWritesBotTeams()
        {
            var humans = new[] { true, true, false, false };
            TeamRaceSeries.SetSeatTeam(0, TeamRaceMode.BLUE);
            TeamRaceSeries.SetSeatTeam(1, TeamRaceMode.BLUE);
            var blue = new List<int>();
            var orange = new List<int>();
            TeamRaceSeries.SplitSeats(humans, blue, orange);
            CollectionAssert.AreEqual(new[] { 0, 1 }, blue);
            CollectionAssert.AreEqual(new[] { 2, 3 }, orange);
            for (int seat = 0; seat < 4; seat++)
                Assert.AreEqual(blue.Contains(seat) ? 0 : 1, TeamRaceSeries.TeamOf(seat), "Cupo " + seat);
        }

        [Test]
        public void SplitMovesAThirdHumanToTheOtherRaft()
        {
            var humans = new[] { true, true, true, false };
            for (int seat = 0; seat < 3; seat++)
                TeamRaceSeries.SetSeatTeam(seat, TeamRaceMode.ORANGE);
            var blue = new List<int>();
            var orange = new List<int>();
            TeamRaceSeries.SplitSeats(humans, blue, orange);
            Assert.AreEqual(2, blue.Count);
            Assert.AreEqual(2, orange.Count);
            CollectionAssert.AreEqual(new[] { 0, 1 }, orange);
            CollectionAssert.AreEqual(new[] { 2, 3 }, blue);
            Assert.AreEqual(TeamRaceMode.BLUE, TeamRaceSeries.TeamOf(2));
        }

        [Test]
        public void GuestSnapshotMatchesTheHostSeries()
        {
            var tracks = new List<LevelData>
            {
                ScriptableObject.CreateInstance<LevelData>(),
                ScriptableObject.CreateInstance<LevelData>(),
                ScriptableObject.CreateInstance<LevelData>()
            };
            try
            {
                TeamRaceSeries.Begin(tracks);
                TeamRaceSeries.RecordRace(TeamRaceMode.ORANGE, 181.5f);
                TeamRaceSeries.Advance();
                TeamRaceSeries.RecordRace(TeamRaceMode.ORANGE, 170.25f);
                var winners = new List<int>(TeamRaceSeries.Winners);
                var times = new List<float>(TeamRaceSeries.Times);

                TeamRaceSeries.Reset();
                TeamRaceSeries.ApplySnapshot(tracks, 1, winners, times);
                Assert.AreEqual(1, TeamRaceSeries.RaceIndex);
                Assert.AreEqual(2, TeamRaceSeries.Wins(TeamRaceMode.ORANGE));
                Assert.AreEqual(0, TeamRaceSeries.Wins(TeamRaceMode.BLUE));
                Assert.AreEqual(TeamRaceMode.ORANGE, TeamRaceSeries.SeriesWinner);
                Assert.IsTrue(TeamRaceSeries.IsOver);
                Assert.IsTrue(TeamRaceSeries.CurrentDecided);
                Assert.AreSame(tracks[1], TeamRaceSeries.CurrentTrack);
                CollectionAssert.AreEqual(times, TeamRaceSeries.Times);

                TeamRaceSeries.ApplySnapshot(tracks, 0, new List<int>(), new List<float>());
                Assert.AreEqual(-1, TeamRaceSeries.SeriesWinner);
                Assert.IsFalse(TeamRaceSeries.CurrentDecided);
            }
            finally
            {
                foreach (var track in tracks)
                    Object.DestroyImmediate(track);
            }
        }

        // PV-71 regeneró la tabla desde el CSV y se perdieron los textos de la sala online; que no vuelva a pasar.
        [Test]
        public void OnlineRoomTextsExistInSpanishAndEnglish()
        {
            var table = Resources.Load<UIStrings>("Strings");
            Assert.IsNotNull(table);
            string[] keys =
            {
                "online.title", "online.leave", "online.connected", "online.host_you", "online.player_you",
                "online.error.host_connection_lost", "online.mode", "online.tracks", "online.switch_team",
                "online.team_seat", "online.return_room", "teamrace.wait_host", "teamrace.lobby.shuffle",
                "mode.teamrace.name", "party.team.blue", "party.team.orange"
            };
            foreach (string key in keys)
            {
                Assert.IsTrue(table.Has(key), key);
                Assert.AreNotEqual(key, table.Get(key, Localization.ENGLISH), key + " (en)");
                Assert.AreNotEqual(key, table.Get(key, Localization.SPANISH), key + " (es)");
            }
        }
    }
}
