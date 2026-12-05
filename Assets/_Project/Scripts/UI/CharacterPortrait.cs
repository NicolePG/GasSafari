using GasSafari.Characters;
using UnityEngine.UI;

namespace GasSafari.UI
{
    public static class CharacterPortrait
    {
        public static string SpriteName(string characterId) =>
            string.IsNullOrEmpty(characterId) ? null : "Portrait_" + characterId;

        internal static void Apply(Image image, CharacterData character)
        {
            image.sprite = UiFactory.Sprite(SpriteName(character != null ? character.id : null));
            image.enabled = image.sprite != null;
            image.color = UnityEngine.Color.white;
            image.preserveAspect = true;
        }
    }
}
