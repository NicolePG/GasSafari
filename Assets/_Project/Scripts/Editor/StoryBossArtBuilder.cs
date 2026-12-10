using GasSafari.Hazards;
using UnityEditor;
using UnityEngine;

namespace GasSafari.Editor
{
    // PV-86: materiales toon del pulpo y del dragón (diseños originales) y los de avisos y disparos, en un asset de Resources.
    public static class StoryBossArtBuilder
    {
        private const string Folder = "Assets/_Project/Art/Bosses/StoryBosses";
        private const string AssetPath = "Assets/_Project/Resources/StoryBossArt.asset";
        private const string MangoPath = "Assets/_Project/Art/Props/PowerUps/P03_Mango.fbx";

        [MenuItem("Gas Safari/Setup/Crear arte de jefes de Historia")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Bosses", "StoryBosses");

            var art = AssetDatabase.LoadAssetAtPath<StoryBossArt>(AssetPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<StoryBossArt>();
                AssetDatabase.CreateAsset(art, AssetPath);
            }

            // Pulpo: cuerpo ovalado verde azulado oscuro, manchas naranjas, ventosas claras y ojos amarillos que brillan.
            art.octopusSkin = Toon("Octopus_Skin", new Color(0.12f, 0.36f, 0.35f), rim: new Color(0.45f, 0.95f, 0.85f));
            art.octopusSpots = Toon("Octopus_Spots", new Color(0.91f, 0.47f, 0.18f));
            art.octopusSuckers = Toon("Octopus_Suckers", new Color(0.86f, 0.78f, 0.62f));
            art.octopusEyes = Toon("Octopus_Eyes", new Color(1f, 0.86f, 0.16f), emission: new Color(1.6f, 1.2f, 0.15f));
            art.octopusBrow = Toon("Octopus_Brow", new Color(0.04f, 0.12f, 0.12f));
            // Dragón: escamas negras y carmesí, cuernos de hueso, ojos ámbar estrechos y alas de membrana oscura.
            art.dragonScales = Toon("Dragon_Scales", new Color(0.08f, 0.06f, 0.08f), rim: new Color(0.75f, 0.12f, 0.18f));
            art.dragonCrimson = Toon("Dragon_Crimson", new Color(0.56f, 0.06f, 0.12f));
            art.dragonHorn = Toon("Dragon_Horn", new Color(0.85f, 0.81f, 0.72f));
            art.dragonEyes = Toon("Dragon_Eyes", new Color(1f, 0.6f, 0.08f), emission: new Color(2f, 0.9f, 0.1f));
            art.dragonMembrane = Toon("Dragon_Membrane", new Color(0.32f, 0.04f, 0.08f));

            art.telegraph = Wake("Boss_Telegraph", new Color(1f, 0.18f, 0.12f, 0.55f), false);
            art.shadow = Wake("Boss_Shadow", new Color(0.02f, 0.03f, 0.05f, 0.45f), false);
            art.fartShot = Wake("Boss_FartShot", new Color(0.55f, 1f, 0.35f, 0.9f), true);
            art.fireball = Wake("Boss_Fireball", new Color(1f, 0.5f, 0.1f, 1f), true);
            art.splash = Wake("Boss_Splash", new Color(0.85f, 0.95f, 1f, 0.7f), false);
            art.pickupGlow = Wake("Boss_PickupGlow", new Color(1f, 0.78f, 0.2f, 0.6f), true);
            art.mango = AssetDatabase.LoadAssetAtPath<GameObject>(MangoPath);

            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log($"[StoryBossArt] materiales listos en {Folder}; mango {(art.mango != null ? "ok" : "FALTA")}");
        }

        private static Material Toon(string name, Color color, Color? rim = null, Color? emission = null)
        {
            var material = Load(name, "GasSafari/SG_Toon");
            material.SetColor("_BaseColor", color);
            material.SetColor("_ShadowColor", Color.Lerp(color, new Color(0.08f, 0.06f, 0.16f), 0.55f));
            material.SetColor("_RimColor", rim ?? Color.Lerp(color, Color.white, 0.5f));
            material.SetFloat("_RimStrength", rim.HasValue ? 0.45f : 0.25f);
            material.SetColor("_EmissionColor", emission ?? Color.black);
            if (emission.HasValue)
                material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Wake(string name, Color tint, bool additive)
        {
            var material = Load(name, "GasSafari/SG_Wake");
            material.SetColor("_Tint", tint);
            material.SetFloat("_DstBlend", additive ? 1f : 10f);
            material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Load(string name, string shader)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                material.shader = Shader.Find(shader);
                return material;
            }
            material = new Material(Shader.Find(shader)) { name = name };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
