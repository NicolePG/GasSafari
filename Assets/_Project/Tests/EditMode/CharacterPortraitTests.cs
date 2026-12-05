using System.Collections.Generic;
using GasSafari.Progression;
using GasSafari.UI;
using NUnit.Framework;
using UnityEngine;

namespace GasSafari.Tests
{
    public class CharacterPortraitTests
    {
        [Test]
        public void EachCharacterHasItsOwnPortrait()
        {
            var skin = Resources.Load<UiSkin>(UiSkin.RESOURCE_PATH);
            var catalog = Resources.Load<GameCatalog>("GameCatalog");
            var names = new HashSet<string>();
            var sprites = new HashSet<Sprite>();
            Assert.That(catalog.characters.Length, Is.EqualTo(5));
            foreach (var character in catalog.characters)
            {
                string name = CharacterPortrait.SpriteName(character.id);
                Assert.That(names.Add(name), Is.True, character.id);
                var sprite = skin.Get(name);
                Assert.That(sprite, Is.Not.Null, character.id);
                Assert.That(sprite.name, Is.EqualTo("Portrait_" + character.id));
                Assert.That(sprite.rect.width, Is.EqualTo(sprite.rect.height), character.id);
                Assert.That(sprites.Add(sprite), Is.True, character.id);
            }
        }

        [TestCase(null)]
        [TestCase("")]
        public void EmptySlotHasNoPortrait(string id)
        {
            Assert.That(CharacterPortrait.SpriteName(id), Is.Null);
        }
    }
}
