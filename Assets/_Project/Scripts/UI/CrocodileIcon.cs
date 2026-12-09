using UnityEngine;

namespace GasSafari.UI
{
    internal static class CrocodileIcon
    {
        internal static RectTransform Create(Transform parent)
        {
            var root = UiFactory.Rect("CrocodileCheckpointIcon", parent);
            var dark = new Color(0.08f, 0.18f, 0.11f);
            var green = new Color(0.43f, 0.72f, 0.25f);
            var yellow = new Color(1f, 0.81f, 0.23f);
            Part(root, "Contorno", dark, 0, 0, 43, 21);
            Part(root, "Cabeza", green, -8, 0, 17, 15);
            Part(root, "Hocico", green, 6, 1, 24, 7);
            Part(root, "Mandíbula", green, 5, -5, 23, 4);
            Part(root, "Ojo", yellow, -5, 5, 6, 5);
            Part(root, "Pupila", dark, -4, 5, 2, 4);
            for (int i = 0; i < 3; i++)
                Part(root, "Diente", UiFactory.Cream, 1 + 5 * i, -2, 2, 3);
            return root;
        }

        private static void Part(RectTransform root, string name, Color color, float x, float y, float width, float height)
        {
            var shape = UiFactory.Picture(root, name, (Sprite)null, color, false);
            UiFactory.Place(shape.rectTransform, Vector2.one * 0.5f, new Vector2(width, height), new Vector2(x, y));
        }
    }
}
