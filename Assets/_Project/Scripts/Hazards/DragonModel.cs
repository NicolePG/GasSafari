using UnityEngine;

namespace GasSafari.Hazards
{
    // Dragón original de PV-86: escamas negras y carmesí, cuernos curvos de hueso, alas de murciélago rasgadas, cola con
    // púas y ojos ámbar estrechos que brillan. Aleteo, respiración, mordisco y caída por script.
    internal sealed class DragonModel : MonoBehaviour
    {
        private static Mesh sphere;
        private static Mesh frustum;
        private static Mesh cone;
        private static Mesh wingMesh;
        private static Mesh wingMeshLeft;
        private static Mesh disc;
        private static readonly Vector3[] WingOutline =
        {
            new Vector3(0.2f, 0f, 1.1f), new Vector3(3.6f, 0f, 2.1f), new Vector3(8.6f, 0f, 0.7f), new Vector3(7.4f, 0f, -1.1f),
            new Vector3(6.6f, 0f, -0.5f), new Vector3(5.7f, 0f, -2.5f), new Vector3(4.7f, 0f, -1.7f), new Vector3(3.7f, 0f, -3f),
            new Vector3(2.5f, 0f, -1.5f), new Vector3(1.4f, 0f, -2.2f), new Vector3(0.2f, 0f, -1.3f)
        };

        private Transform body;
        private Transform neck;
        private Transform jaw;
        private Transform leftWing;
        private Transform rightWing;
        private readonly Transform[] tail = new Transform[8];
        private Transform shadow;
        private Renderer[] eyes;
        private MaterialPropertyBlock eyeBlock;
        private float clock;
        private float flinch;
        private float yaw;

        // Escala del dragón posado (PV-86): ~11 m de alas y poco más de 2 m de alto, para caber en la cámara de la balsa.
        internal const float FightScale = 0.5f;

        internal static DragonModel Create(Transform parent, StoryBossArt art)
        {
            sphere ??= BossMeshes.Sphere(14, 9, "Cuerpo del dragón");
            frustum ??= BossMeshes.Frustum(0.72f, 8, "Tramo del dragón");
            cone ??= BossMeshes.Frustum(0.02f, 6, "Púa del dragón");
            wingMesh ??= BossMeshes.Fan(WingOutline, "Ala rasgada del dragón");
            if (wingMeshLeft == null)
            {
                var mirrored = new Vector3[WingOutline.Length];
                for (int i = 0; i < mirrored.Length; i++)
                    mirrored[i] = new Vector3(-WingOutline[i].x, 0f, WingOutline[i].z);
                wingMeshLeft = BossMeshes.Fan(mirrored, "Ala rasgada izquierda del dragón");
            }
            disc ??= BossMeshes.Disc(28, "Sombra del dragón");
            var root = new GameObject("Dragon", typeof(DragonModel));
            root.transform.SetParent(parent, false);
            var model = root.GetComponent<DragonModel>();
            model.Build(art);
            root.SetActive(false);
            return model;
        }

        private void Build(StoryBossArt art)
        {
            body = Joint(transform, "Cuerpo", Vector3.zero);
            Piece(body, "Lomo", sphere, art.dragonScales, Vector3.zero, new Vector3(1.7f, 1.45f, 3.3f));
            Piece(body, "Vientre", sphere, art.dragonCrimson, new Vector3(0f, -0.45f, 0.3f), new Vector3(1.35f, 1f, 2.7f));
            for (int i = 0; i < 6; i++)
                Piece(body, "Púa del lomo", cone, i % 2 == 0 ? art.dragonCrimson : art.dragonHorn, new Vector3(0f, 1.25f, 2f - i * 0.85f),
                    new Vector3(0.28f, 0.18f, 1.1f - i * 0.08f), -62f);
            neck = Joint(body, "Cuello", new Vector3(0f, 0.6f, 2.7f));
            var link = neck;
            for (int i = 0; i < 3; i++)
            {
                link = Joint(link, "Tramo del cuello", i == 0 ? Vector3.zero : Vector3.forward * 1.05f);
                link.localRotation = Quaternion.Euler(i == 0 ? -32f : 8f, 0f, 0f);
                Piece(link, "Escamas", frustum, art.dragonScales, Vector3.zero, new Vector3(0.85f - i * 0.12f, 0.85f - i * 0.12f, 1.2f));
            }
            var head = Joint(link, "Cabeza", Vector3.forward * 1.2f);
            head.localRotation = Quaternion.Euler(30f, 0f, 0f);
            Piece(head, "Cráneo", sphere, art.dragonScales, new Vector3(0f, 0.15f, 0.3f), new Vector3(0.95f, 0.75f, 1.2f));
            Piece(head, "Hocico", frustum, art.dragonScales, new Vector3(0f, 0.05f, 0.9f), new Vector3(0.62f, 0.42f, 1.5f));
            jaw = Joint(head, "Mandíbula", new Vector3(0f, -0.3f, 0.6f));
            Piece(jaw, "Mandíbula inferior", frustum, art.dragonCrimson, Vector3.zero, new Vector3(0.5f, 0.22f, 1.65f));
            eyes = new Renderer[2];
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = Piece(head, "Ojo", sphere, art.dragonEyes, new Vector3(side * 0.62f, 0.42f, 0.75f), new Vector3(0.3f, 0.075f, 0.2f));
                eye.localRotation = Quaternion.Euler(0f, side * 18f, side * -16f);
                eyes[side < 0 ? 0 : 1] = eye.GetComponent<Renderer>();
                Piece(head, "Ceja", sphere, art.dragonScales, new Vector3(side * 0.6f, 0.55f, 0.72f), new Vector3(0.38f, 0.1f, 0.26f))
                    .localRotation = Quaternion.Euler(0f, 0f, side * -22f);
                var horn = Joint(head, "Cuerno", new Vector3(side * 0.5f, 0.6f, -0.1f));
                horn.localRotation = Quaternion.Euler(-55f, side * 28f, 0f);
                for (int i = 0; i < 4; i++)
                {
                    horn = Joint(horn, "Tramo del cuerno", i == 0 ? Vector3.zero : Vector3.forward * 0.55f);
                    if (i > 0)
                        horn.localRotation = Quaternion.Euler(34f, 0f, 0f);
                    Piece(horn, "Hueso", i == 3 ? cone : frustum, art.dragonHorn, Vector3.zero,
                        new Vector3(0.2f - i * 0.04f, 0.2f - i * 0.04f, 0.6f));
                }
                for (int i = 0; i < 4; i++)
                    Piece(head, "Colmillo", cone, art.dragonHorn, new Vector3(side * 0.28f, -0.25f, 1.15f + i * 0.17f),
                        new Vector3(0.06f, 0.06f, 0.22f), 90f);
                var wing = Joint(body, "Ala", new Vector3(side * 1.3f, 0.9f, 0.9f));
                Piece(wing, "Membrana", side > 0 ? wingMesh : wingMeshLeft, art.dragonMembrane, Vector3.zero, Vector3.one);
                Bone(wing, art.dragonScales, new Vector3(side * 8.6f, 0f, 0.7f));
                Bone(wing, art.dragonScales, new Vector3(side * 5.7f, 0f, -2.5f));
                Bone(wing, art.dragonScales, new Vector3(side * 3.7f, 0f, -3f));
                if (side < 0)
                    leftWing = wing;
                else
                    rightWing = wing;
                for (int leg = 0; leg < 2; leg++)
                {
                    var limb = Joint(body, "Pata", new Vector3(side * 0.95f, -0.9f, leg == 0 ? 1.4f : -1.5f));
                    limb.localRotation = Quaternion.Euler(70f, 0f, 0f);
                    Piece(limb, "Pierna", frustum, art.dragonScales, Vector3.zero, new Vector3(0.38f, 0.38f, 1.2f));
                    Piece(limb, "Garra", cone, art.dragonHorn, Vector3.forward * 1.2f, new Vector3(0.16f, 0.16f, 0.45f));
                }
            }
            var segment = Joint(body, "Cola", new Vector3(0f, 0.1f, -3f));
            for (int i = 0; i < tail.Length; i++)
            {
                segment = Joint(segment, "Tramo de la cola", i == 0 ? Vector3.zero : Vector3.back * 0.95f);
                float r = 0.75f * Mathf.Pow(0.8f, i);
                Piece(segment, "Escamas", frustum, art.dragonScales, Vector3.zero, new Vector3(r, r, 1.05f))
                    .localRotation = Quaternion.Euler(0f, 180f, 0f);
                Piece(segment, "Púa", cone, art.dragonCrimson, new Vector3(0f, r * 0.8f, -0.4f), new Vector3(r * 0.4f, r * 0.3f, 0.7f))
                    .localRotation = Quaternion.Euler(-58f, 180f, 0f);
                tail[i] = segment;
            }
            Piece(segment, "Punta", sphere, art.dragonCrimson, Vector3.back * 1f, new Vector3(0.55f, 0.12f, 0.6f));
            Piece(segment, "Púa final", cone, art.dragonHorn, Vector3.back * 1.4f, new Vector3(0.18f, 0.18f, 0.9f))
                .localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (var renderer in GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            shadow = new GameObject("Sombra", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            shadow.SetParent(transform.parent, false);
            shadow.GetComponent<MeshFilter>().sharedMesh = disc;
            var shadowRenderer = shadow.GetComponent<MeshRenderer>();
            shadowRenderer.sharedMaterial = art.shadow;
            shadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shadow.gameObject.SetActive(false);
            eyeBlock = new MaterialPropertyBlock();
        }

        private static void Bone(Transform wing, Material material, Vector3 tip)
        {
            var bone = Piece(wing, "Hueso del ala", frustum, material, Vector3.zero, new Vector3(0.14f, 0.14f, tip.magnitude));
            bone.localRotation = Quaternion.LookRotation(tip);
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private static Transform Piece(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale,
            float pitch = 0f)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            part.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            part.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        internal void Flinch() => flinch = 1f;

        internal void Apply(StoryBossState state, float waterY, float dt)
        {
            bool visible = state.IsVisible;
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
                shadow.gameObject.SetActive(visible);
                if (visible)
                {
                    transform.position = state.BodyPosition;
                    yaw = state.BodyYaw;
                }
            }
            if (!visible)
                return;
            clock += dt;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 2.5f);
            float blend = 1f - Mathf.Exp(-12f * dt);
            yaw = Mathf.LerpAngle(yaw, state.BodyYaw, blend);
            bool diving = state.IsFighting && state.AttackMask == 2 && state.AttackStage == 2;
            bool breathing = state.IsFighting && state.AttackMask == 1 && state.AttackStage == 1;
            bool falling = state.Phase == BossPhase.Defeated;
            float pitch = diving ? Mathf.Lerp(28f, -20f, state.AttackProgress) : state.Phase == BossPhase.Entering ? 18f : -6f;
            float roll = falling ? state.PhaseTime * 140f : Mathf.Sin(clock * 0.9f) * 6f;
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, state.BodyPosition, blend),
                Quaternion.Euler(pitch - flinch * 14f, yaw, roll));

            transform.localScale = Vector3.one * FightScale;
            bool perched = state.IsFighting && !diving;
            float flapSpeed = falling ? 2f : diving ? 3f : state.Phase == BossPhase.Entering ? 7f : perched ? 3.4f : 5.2f;
            // Posado sobre el agua aletea corto (las puntas no salen del encuadre); al volar, aleteo completo.
            float flap = falling ? -20f : perched ? Mathf.Sin(clock * flapSpeed) * 9f - 6f : Mathf.Sin(clock * flapSpeed) * (diving ? 12f : 38f) + 8f;
            rightWing.localRotation = Quaternion.Euler(0f, diving ? -30f : -8f, flap);
            leftWing.localRotation = Quaternion.Euler(0f, diving ? 30f : 8f, -flap);
            body.localPosition = Vector3.up * Mathf.Sin(clock * flapSpeed - 1.2f) * 0.35f;
            float breath = Mathf.Sin(clock * 2.1f);
            body.localScale = new Vector3(1f + breath * 0.03f, 1f + breath * 0.04f, 1f);
            neck.localRotation = Quaternion.Euler(breathing ? -12f * state.AttackProgress : Mathf.Sin(clock * 1.1f) * 5f, 0f, 0f);
            float bite = breathing ? Mathf.SmoothStep(0f, 1f, state.AttackProgress) : diving ? 0.8f : 0.08f + 0.08f * Mathf.Sin(clock * 3f);
            jaw.localRotation = Quaternion.Euler(10f + bite * 34f, 0f, 0f);
            for (int i = 0; i < tail.Length; i++)
                tail[i].localRotation = Quaternion.Euler(Mathf.Sin(clock * 1.6f - i * 0.5f) * 5f + (i == 0 ? 12f : 4f),
                    Mathf.Sin(clock * 2.2f - i * 0.6f) * 11f + (perched ? 22f : 0f), 0f);

            float glow = falling ? 0.15f : 1.2f + 0.5f * Mathf.Sin(clock * 4f) + (breathing ? 2f * state.AttackProgress : 0f);
            eyeBlock.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.05f) * (2.4f * glow));
            for (int i = 0; i < eyes.Length; i++)
                eyes[i].SetPropertyBlock(eyeBlock);

            float height = Mathf.Max(0f, transform.position.y - waterY);
            shadow.position = new Vector3(transform.position.x, waterY + 0.05f, transform.position.z);
            float size = Mathf.Lerp(7.5f, 3f, Mathf.Clamp01(height / 40f)) * FightScale;
            shadow.localScale = new Vector3(size, 1f, size * 1.3f);
            shadow.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void OnDestroy()
        {
            if (shadow != null)
                Destroy(shadow.gameObject);
        }
    }
}
