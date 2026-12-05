using GasSafari.Modes;
using UnityEditor;
using UnityEngine;

namespace GasSafari.Editor
{
    // M10-02 (docs/06 §1, provisional): Balsa Chocona (piscina redonda de 10 m con mini balsas y frijoles), Relevo de
    // Pedos (canal recto de dos carriles con muelle al medio) y Tiro al Coco (piscina rectangular con las mini balsas
    // amarradas al sur y la feria de cocos sobre postes al norte).
    public static partial class PartyArenaBuilder
    {
        private const string BEANS_PREFAB = "Assets/_Project/Prefabs/PowerUps/P01_Beans.prefab";

        [MenuItem("Gas Safari/Setup/Fiesta: rehacer solo los minijuegos de M10-02")]
        public static void BuildM10Only()
        {
            var games = BuildData();
            BuildBump(games[5]);
            BuildRelay(games[6]);
            BuildShot(games[7]);
            AddToBuildSettings(games);
            AssetDatabase.SaveAssets();
            Debug.Log("M10-02 Fiesta: Balsa Chocona, Relevo de Pedos y Tiro al Coco listos");
        }

        private static GameObject[] MiniModels()
        {
            var models = new GameObject[4];
            for (int i = 0; i < 4; i++)
                models[i] = AssetDatabase.LoadAssetAtPath<GameObject>(MINI_PREFABS + (i + 1) + ".prefab");
            return models;
        }

        // ---------------------------------------------------------------- Balsa Chocona
        private static void BuildBump(PartyGameData data)
        {
            var scene = Begin();
            try
            {
                const float radius = 10f;
                var root = Common(data, scene, out var spawner, new Vector3(0f, 14.5f, -12.5f), new Vector3(0f, 0f, -0.8f));
                var game = root.AddComponent<BalsaChoconaGame>();
                RoundPool(root.transform, radius, Mat("M_Party_DeckStripeGreen", new Color(0.35f, 0.85f, 0.4f)));
                var spawns = new Transform[4];
                var corners = new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) };
                for (int i = 0; i < 4; i++)
                {
                    var position = new Vector3(corners[i].x * 4.6f, 0.3f, corners[i].y * 4.6f);
                    var look = Quaternion.LookRotation(-new Vector3(position.x, 0f, position.z).normalized);
                    spawns[i] = Marker(root.transform, "Spawn_J" + (i + 1), position, look);
                }
                game.Configure(data, spawner, Balance);
                game.ConfigureArena(spawns, MiniModels(), AssetDatabase.LoadAssetAtPath<GameObject>(BEANS_PREFAB), 7f);
                Save(scene, data.sceneName);
            }
            finally
            {
                End(scene);
            }
        }

        // ---------------------------------------------------------------- Relevo de Pedos
        private static void BuildRelay(PartyGameData data)
        {
            var scene = Begin();
            try
            {
                const float hx = 18f, laneWidth = 8f, pier = 1f;
                float hz = pier * 0.5f + laneWidth;
                // Línea de relevo: los últimos relayZone metros del carril (la balsa de 2 m de radio la cruza con el centro).
                float zone = hx - data.relayZone;
                var root = Common(data, scene, out var spawner, new Vector3(0f, 25f, -24f), new Vector3(0f, 0f, -1.5f));
                var game = root.AddComponent<RelevoPedosGame>();
                Water(root.transform, new Vector2(hx + 4f, hz + 4f));
                var deck = Mat("M_Party_Deck", new Color(0.95f, 0.86f, 0.66f));
                var arena = new GameObject("Arena").transform;
                arena.SetParent(root.transform, false);
                Block(arena, "Wall_N", new Vector3(0f, 0f, hz + 2f), new Vector3(2f * hx + 8f, 0f, 4f), deck);
                Block(arena, "Wall_S", new Vector3(0f, 0f, -hz - 2f), new Vector3(2f * hx + 8f, 0f, 4f), deck);
                Block(arena, "Wall_E", new Vector3(hx + 2f, 0f, 0f), new Vector3(4f, 0f, 2f * hz), deck);
                Block(arena, "Wall_W", new Vector3(-hx - 2f, 0f, 0f), new Vector3(4f, 0f, 2f * hz), deck);
                // Muelle entre los dos carriles, a la altura del borde.
                Block(arena, "Pier", Vector3.zero, new Vector3(2f * hx, 0f, pier), Mat("M_Party_Pier", new Color(0.62f, 0.45f, 0.3f)));
                Skirt(arena, hx + 4f, hz + 4f);

                float laneCenter = pier * 0.5f + laneWidth * 0.5f;
                var lanes = new[] { laneCenter, -laneCenter };
                var materials = new[] { Mat("M_Party_Team0", BalsaGolGame.TeamColors[0]), Mat("M_Party_Team1", BalsaGolGame.TeamColors[1]) };
                var spawns = new Transform[2];
                var white = Mat("M_Party_Buoy", new Color(1f, 0.97f, 0.9f));
                for (int team = 0; team < 2; team++)
                {
                    spawns[team] = Marker(root.transform, "Spawn_Team" + team, new Vector3(-hx + 2.6f, 0.3f, lanes[team]), Quaternion.Euler(0f, 90f, 0f));
                    // Líneas de relevo: boyas del color del equipo de lado a lado del carril, en los dos extremos.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (float z = -laneWidth * 0.5f + 0.6f; z <= laneWidth * 0.5f - 0.5f; z += 1.2f)
                            Visual(arena, PrimitiveType.Sphere, "RelayBuoy", new Vector3(side * zone, 0.05f, lanes[team] + z), new Vector3(0.4f, 0.3f, 0.4f), materials[team]);
                        Visual(arena, PrimitiveType.Cylinder, "RelayPole", new Vector3(side * zone, 1.6f, team == 0 ? hz + 0.3f : -hz - 0.3f), new Vector3(0.15f, 0.8f, 0.15f), materials[team]);
                    }
                    // Media cancha (solo se ve).
                    Visual(arena, PrimitiveType.Sphere, "MidBuoy", new Vector3(0f, 0.05f, lanes[team] + laneWidth * 0.5f - 0.4f), new Vector3(0.35f, 0.25f, 0.35f), white);
                }
                game.Configure(data, spawner, Balance);
                game.ConfigureArena(spawns, lanes, new Vector2(-zone, zone), AssetDatabase.LoadAssetAtPath<GameObject>(BEANS_PREFAB), new[] { -6f, 6f }, materials,
                    new[] { AssetDatabase.LoadAssetAtPath<GameObject>(MINI_PREFABS + "1.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>(MINI_PREFABS + "2.prefab") }, 1.4f);
                Save(scene, data.sceneName);
            }
            finally
            {
                End(scene);
            }
        }

        // ---------------------------------------------------------------- Tiro al Coco
        private static readonly Vector2[] CoconutPosts =
        {
            new Vector2(-10f, 0f), new Vector2(-5f, 2.5f), new Vector2(0f, 0.5f), new Vector2(5f, 2.5f), new Vector2(10f, 0f),
            new Vector2(-7f, 6f), new Vector2(0f, 7.5f), new Vector2(7f, 6f),
        };

        private static void BuildShot(PartyGameData data)
        {
            var scene = Begin();
            try
            {
                const float hx = 14f, hz = 11f, coconutHeight = 2.1f;
                var root = Common(data, scene, out var spawner, new Vector3(0f, 17f, -19f), new Vector3(0f, 0f, 1f));
                var game = root.AddComponent<TiroCocoGame>();
                Water(root.transform, new Vector2(hx + 4f, hz + 4f));
                var deck = Mat("M_Party_Deck", new Color(0.95f, 0.86f, 0.66f));
                var arena = new GameObject("Arena").transform;
                arena.SetParent(root.transform, false);
                Block(arena, "Wall_N", new Vector3(0f, 0f, hz + 2f), new Vector3(2f * hx + 8f, 0f, 4f), deck);
                Block(arena, "Wall_S", new Vector3(0f, 0f, -hz - 2f), new Vector3(2f * hx + 8f, 0f, 4f), deck);
                Block(arena, "Wall_E", new Vector3(hx + 2f, 0f, 0f), new Vector3(4f, 0f, 2f * hz), deck);
                Block(arena, "Wall_W", new Vector3(-hx - 2f, 0f, 0f), new Vector3(4f, 0f, 2f * hz), deck);
                Skirt(arena, hx + 4f, hz + 4f);
                Awning(arena, hz + 2.5f, hx);

                var spawns = new Transform[4];
                for (int i = 0; i < 4; i++)
                    spawns[i] = Marker(root.transform, "Spawn_J" + (i + 1), new Vector3(-7.5f + 5f * i, 0.3f, -8f), Quaternion.identity);

                var shell = Mat("M_Party_Coconut", new Color(0.45f, 0.28f, 0.14f));
                var gold = Mat("M_Party_GoldCoconut", new Color(1f, 0.8f, 0.15f));
                var post = Mat("M_Party_Pier", new Color(0.62f, 0.45f, 0.3f));
                var stripe = Mat("M_Party_DeckStripe", new Color(0.35f, 0.75f, 0.95f));
                var targets = new CoconutTarget[CoconutPosts.Length + 1];
                for (int i = 0; i < CoconutPosts.Length; i++)
                    targets[i] = Coconut(root.transform, "Coconut_" + (i + 1), new Vector3(CoconutPosts[i].x, 0f, CoconutPosts[i].y), coconutHeight, shell, post, null, 1, 0f);
                targets[CoconutPosts.Length] = Coconut(root.transform, "Coconut_Gold", new Vector3(0f, 0f, 9.5f), coconutHeight, gold, post, stripe, data.goldenPoints, 9f);
                game.Configure(data, spawner, Balance);
                game.ConfigureArena(spawns, MiniModels(), targets, shell);
                Save(scene, data.sceneName);
            }
            finally
            {
                End(scene);
            }
        }

        // Poste en el agua con el coco arriba; el dorado lleva una boya y va y viene en X.
        private static CoconutTarget Coconut(Transform parent, string name, Vector3 position, float height, Material shell, Material post,
            Material buoy, int points, float travel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            Visual(go.transform, PrimitiveType.Cylinder, "Post", new Vector3(0f, (height - 0.3f + POOL_FLOOR) * 0.5f, 0f), new Vector3(0.22f, (height - 0.3f - POOL_FLOOR) * 0.5f, 0.22f), post);
            if (buoy != null)
                Visual(go.transform, PrimitiveType.Cylinder, "Buoy", new Vector3(0f, 0.05f, 0f), new Vector3(1.3f, 0.15f, 1.3f), buoy);
            Visual(go.transform, PrimitiveType.Sphere, "Shell", new Vector3(0f, height, 0f), new Vector3(0.72f, 0.66f, 0.72f), shell);
            var target = go.AddComponent<CoconutTarget>();
            target.Configure(go.transform.Find("Shell"), points, travel, 2.5f);
            return target;
        }

        // Toldo de feria a rayas detrás de los cocos (solo se ve).
        private static void Awning(Transform parent, float z, float hx)
        {
            var red = Mat("M_Party_AwningRed", new Color(0.9f, 0.25f, 0.25f));
            var white = Mat("M_Party_Buoy", new Color(1f, 0.97f, 0.9f));
            const float width = 2f;
            int count = Mathf.CeilToInt(2f * hx / width);
            for (int i = 0; i < count; i++)
            {
                float x = -hx + width * (i + 0.5f);
                Visual(parent, PrimitiveType.Cube, "Awning_" + i, new Vector3(x, 4.2f, z), new Vector3(width, 0.15f, 3f), i % 2 == 0 ? red : white);
            }
            for (int side = -1; side <= 1; side += 2)
                Visual(parent, PrimitiveType.Cylinder, "AwningPole", new Vector3(side * hx, 2.5f, z - 1.2f), new Vector3(0.2f, 1.7f, 0.2f), white);
        }
    }
}
