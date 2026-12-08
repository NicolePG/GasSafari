using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Online;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;

namespace GasSafari.Tests
{
    // PV-83: instrucciones por rol en la sala online y aviso al empezar con varios jugadores.
    public class CrewGuideTests
    {
        [Test]
        public void RoomGuide_PicksTheTextForEachRole()
        {
            Assert.AreEqual(OnlineRoomGuide.EntryKey, OnlineRoomGuide.Key(false, false, true));
            Assert.AreEqual(OnlineRoomGuide.JoinKey, OnlineRoomGuide.Key(false, false, false), "solo unirse: pedir el código");
            Assert.AreEqual(OnlineRoomGuide.HostKey, OnlineRoomGuide.Key(true, true, true));
            Assert.AreEqual(OnlineRoomGuide.GuestKey, OnlineRoomGuide.Key(true, false, true));
        }

        [Test]
        public void RoomGuide_CountsOnlyPeople()
        {
            var roster = new OnlineRoster();
            Assert.AreEqual(0, OnlineRoomGuide.Humans(roster));
            roster.Add(0);
            roster.Add(7);
            Assert.AreEqual(2, OnlineRoomGuide.Humans(roster));
        }

        [Test]
        public void RoomGuide_TextsExistAndShowTheCount()
        {
            var table = LocalizedText.Table;
            foreach (string key in new[] { OnlineRoomGuide.EntryKey, OnlineRoomGuide.JoinKey, OnlineRoomGuide.HostKey, OnlineRoomGuide.GuestKey })
                Assert.IsTrue(table.Has(key), key);
            StringAssert.Contains("(2/4)", table.Format(OnlineRoomGuide.HostKey, 2, 4));
            StringAssert.Contains("Iniciar partida", table.Format(OnlineRoomGuide.HostKey, 2, 4), "el botón se llama así");
        }

        [Test]
        public void CoopTip_OnlyWithSeveralPeopleOrOnline()
        {
            var human = new PlayerSlot(0, Color.white, null, null);
            var friend = new PlayerSlot(1, Color.white, null, null);
            var bot = new PlayerSlot(2, Color.white, null, null) { IsBot = true };
            var remote = new PlayerSlot(3, Color.white, null, null) { IsRemote = true };
            Assert.IsNull(GameplayControlHints.CoopTipKey(new List<PlayerSlot> { human, bot }, false), "solo con bots: sin aviso");
            Assert.AreEqual("gameplay.tip.coop", GameplayControlHints.CoopTipKey(new List<PlayerSlot> { human, friend, bot }, false));
            Assert.AreEqual("gameplay.tip.online", GameplayControlHints.CoopTipKey(new List<PlayerSlot> { human, remote }, false));
            Assert.AreEqual("gameplay.tip.online", GameplayControlHints.CoopTipKey(new List<PlayerSlot> { human }, true), "invitado");
            StringAssert.Contains("SYNC", LocalizedText.Table.Get("gameplay.tip.coop"));
        }
    }
}
