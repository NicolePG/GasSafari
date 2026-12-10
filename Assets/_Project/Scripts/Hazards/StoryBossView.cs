using UnityEngine;

namespace GasSafari.Hazards
{
    // Avisos en el agua, disparos y mangos flotantes de StoryBossState (igual en anfitrión e invitado, PV-86).
    internal sealed class StoryBossView
    {
        private static Mesh disc;
        private static Mesh band;
        private static Mesh ball;
        private static readonly int Tint = Shader.PropertyToID("_Tint");

        private readonly Transform root;
        private readonly StoryBossArt art;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Renderer[] telegraphs = new Renderer[StoryBossState.Telegraphs];
        private readonly MeshFilter[] telegraphShapes = new MeshFilter[StoryBossState.Telegraphs];
        private readonly Transform[,] shots = new Transform[StoryBossState.Shots, 5];
        private readonly Transform[] pickups = new Transform[StoryBossState.Pickups];
        private readonly BossShot[] shownShot = new BossShot[StoryBossState.Shots];
        private float clock;

        internal StoryBossView(Transform parent)
        {
            art = StoryBossArt.Load();
            disc ??= BossMeshes.Disc(40, "Aviso circular del jefe");
            band ??= BossMeshes.Band("Aviso de carril del jefe");
            ball ??= BossMeshes.Sphere(10, 7, "Bola del jefe");
            root = new GameObject("StoryBossView").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < telegraphs.Length; i++)
            {
                var go = Piece("Aviso", disc, art != null ? art.telegraph : null, false);
                telegraphShapes[i] = go.GetComponent<MeshFilter>();
                telegraphs[i] = go.GetComponent<Renderer>();
            }
            for (int i = 0; i < StoryBossState.Shots; i++)
            {
                shots[i, (int)BossShot.Mango] = Mango("Mango lanzado", 1.1f);
                shots[i, (int)BossShot.Fart] = Piece("Pedo", ball, art != null ? art.fartShot : null, false).transform;
                shots[i, (int)BossShot.BigFart] = Piece("Pedo en equipo", ball, art != null ? art.fartShot : null, false).transform;
                shots[i, (int)BossShot.Fireball] = Piece("Bola de fuego", ball, art != null ? art.fireball : null, false).transform;
            }
            for (int i = 0; i < pickups.Length; i++)
            {
                pickups[i] = Mango("Mango flotante", 1.25f);
                var halo = Piece("Brillo", disc, art != null ? art.pickupGlow : null, false).transform;
                halo.gameObject.SetActive(true);
                halo.SetParent(pickups[i], false);
                halo.localPosition = Vector3.down * 0.35f;
                halo.localScale = Vector3.one * 0.9f;
            }
        }

        private Transform Mango(string name, float size)
        {
            Transform mango;
            if (art != null && art.mango != null)
            {
                mango = Object.Instantiate(art.mango, root).transform;
                mango.name = name;
                foreach (var collider in mango.GetComponentsInChildren<Collider>())
                    Object.Destroy(collider);
            }
            else
                mango = Piece(name, ball, art != null ? art.octopusSpots : null, false).transform;
            mango.localScale = Vector3.one * size;
            mango.gameObject.SetActive(false);
            return mango;
        }

        private GameObject Piece(string name, Mesh mesh, Material material, bool shadows)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        internal void Apply(StoryBossState state, float dt)
        {
            clock += dt;
            float blend = 1f - Mathf.Exp(-18f * dt);
            for (int i = 0; i < telegraphs.Length; i++)
            {
                var go = telegraphs[i].gameObject;
                bool on = state.TelegraphOn[i] && state.IsVisible;
                if (go.activeSelf != on)
                    go.SetActive(on);
                if (!on)
                    continue;
                var size = state.TelegraphSize[i];
                bool round = Mathf.Abs(size.x - size.z) < 0.01f;
                telegraphShapes[i].sharedMesh = round ? disc : band;
                go.transform.SetPositionAndRotation(state.TelegraphCenter[i] + Vector3.up * 0.08f, Quaternion.Euler(0f, size.y, 0f));
                go.transform.localScale = round ? new Vector3(size.x * 0.5f, 1f, size.x * 0.5f) : new Vector3(size.x, 1f, size.z);
                float progress = state.TelegraphProgress[i];
                float flash = 0.5f + 0.5f * Mathf.Sin(clock * Mathf.Lerp(9f, 26f, progress));
                block.SetColor(Tint, new Color(1f, Mathf.Lerp(0.45f, 0.08f, progress), 0.05f, Mathf.Lerp(0.35f, 0.85f, progress) * (0.7f + 0.3f * flash)));
                telegraphs[i].SetPropertyBlock(block);
            }

            for (int i = 0; i < StoryBossState.Shots; i++)
            {
                var kind = state.ShotKind[i];
                if (shownShot[i] != kind)
                {
                    if (shownShot[i] != BossShot.None)
                        shots[i, (int)shownShot[i]].gameObject.SetActive(false);
                    shownShot[i] = kind;
                    if (kind != BossShot.None)
                    {
                        shots[i, (int)kind].position = state.ShotPosition[i];
                        shots[i, (int)kind].gameObject.SetActive(true);
                    }
                }
                if (kind == BossShot.None)
                    continue;
                var shot = shots[i, (int)kind];
                shot.position = Vector3.Lerp(shot.position, state.ShotPosition[i], blend);
                float pulse = 1f + 0.18f * Mathf.Sin(clock * 20f + i);
                shot.localScale = Vector3.one * pulse * (kind == BossShot.Fireball ? 1.6f : kind == BossShot.BigFart ? 1.5f : kind == BossShot.Fart ? 0.7f : 1.1f);
                if (kind == BossShot.Mango)
                    shot.rotation = Quaternion.Euler(clock * 540f, clock * 200f, 0f);
            }

            for (int i = 0; i < pickups.Length; i++)
            {
                var mango = pickups[i];
                bool on = state.PickupOn[i] && state.IsVisible;
                if (mango.gameObject.activeSelf != on)
                {
                    mango.gameObject.SetActive(on);
                    if (on)
                        mango.position = state.PickupPosition[i];
                }
                if (!on)
                    continue;
                var target = state.PickupPosition[i] + Vector3.up * (0.35f + 0.2f * Mathf.Sin(clock * 6f + i));
                mango.SetPositionAndRotation(Vector3.Lerp(mango.position, target, blend), Quaternion.Euler(0f, clock * 90f + i * 40f, 0f));
            }
        }

        internal void Dispose()
        {
            if (root != null)
                Object.Destroy(root.gameObject);
        }
    }
}
