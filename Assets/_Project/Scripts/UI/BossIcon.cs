using GasSafari.Level;
using UnityEngine;

namespace GasSafari.UI
{
    // Icono del pulpo o del dragón sobre la marca de la barra de recorrido donde aparece (PV-86).
    internal static class BossIcon
    {
        internal static RectTransform Create(Transform parent, StoryBossKind kind)
        {
            var root = UiFactory.Rect(kind == StoryBossKind.Octopus ? "OctopusIcon" : "DragonIcon", parent);
            if (kind == StoryBossKind.Octopus)
                Octopus(root);
            else
                Dragon(root);
            return root;
        }

        private static void Octopus(RectTransform root)
        {
            var dark = new Color(0.04f, 0.12f, 0.12f);
            var teal = new Color(0.14f, 0.42f, 0.4f);
            var orange = new Color(0.95f, 0.52f, 0.18f);
            var yellow = new Color(1f, 0.86f, 0.2f);
            Part(root, "Contorno", dark, 0, 2, 30, 22);
            Part(root, "Manto", teal, 0, 4, 24, 16);
            for (int i = 0; i < 4; i++)
                Part(root, "Tentáculo", teal, -10 + 6.6f * i, -8, 4, 9);
            Part(root, "Mancha", orange, -6, 9, 4, 3);
            Part(root, "Mancha", orange, 7, 8, 3, 3);
            Part(root, "Ojo", yellow, -5, 2, 6, 4);
            Part(root, "Ojo", yellow, 5, 2, 6, 4);
            Part(root, "Pupila", dark, -5, 2, 2, 4);
            Part(root, "Pupila", dark, 5, 2, 2, 4);
            Part(root, "Ceja", dark, -5, 6, 7, 2, -20f);
            Part(root, "Ceja", dark, 5, 6, 7, 2, 20f);
        }

        private static void Dragon(RectTransform root)
        {
            var black = new Color(0.07f, 0.05f, 0.07f);
            var crimson = new Color(0.62f, 0.08f, 0.14f);
            var horn = new Color(0.86f, 0.82f, 0.72f);
            var amber = new Color(1f, 0.62f, 0.12f);
            Part(root, "AlaIzquierda", crimson, -11, 3, 14, 9, 24f);
            Part(root, "AlaDerecha", crimson, 11, 3, 14, 9, -24f);
            Part(root, "Contorno", black, 0, 0, 20, 20);
            Part(root, "Hocico", black, 0, -8, 12, 8);
            Part(root, "Cuerno", horn, -6, 11, 3, 8, 20f);
            Part(root, "Cuerno", horn, 6, 11, 3, 8, -20f);
            Part(root, "Ojo", amber, -4, 1, 6, 2, -12f);
            Part(root, "Ojo", amber, 4, 1, 6, 2, 12f);
            Part(root, "Fuego", amber, 0, -14, 4, 4);
        }

        private static void Part(RectTransform root, string name, Color color, float x, float y, float width, float height,
            float angle = 0f)
        {
            var shape = UiFactory.Picture(root, name, (Sprite)null, color, false);
            UiFactory.Place(shape.rectTransform, Vector2.one * 0.5f, new Vector2(width, height), new Vector2(x, y));
            shape.rectTransform.pivot = Vector2.one * 0.5f;
            shape.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
        }
    }
}
