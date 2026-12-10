using UnityEngine;

namespace GasSafari.Hazards
{
    // Pulpo gigante original de PV-86: manto ovalado verde azulado oscuro con manchas naranjas, ojos amarillos que brillan
    // bajo un ceño furioso, ventosas claras y 8 tentáculos. Se anima por script (senos, respiración, golpes).
    internal sealed class OctopusModel : MonoBehaviour
    {
        internal const float BodyBehind = 3.6f;
        private const int Segments = 9;
        private const int AttackArms = 3;
        private const float SinkDepth = 13f;

        private sealed class Arm
        {
            internal Transform Root;
            internal readonly Transform[] Joints = new Transform[Segments];
            internal float Phase;
            internal float Lift;
            internal float Slam;
            internal float Yaw;
        }

        private static Mesh sphere;
        private static Mesh frustum;
        private readonly Arm[] arms = new Arm[8];
        private Transform body;
        private Transform mantle;
        private Renderer[] eyes;
        private MaterialPropertyBlock eyeBlock;
        private float flinch;
        private float clock;
        private float sink = SinkDepth;

        internal static OctopusModel Create(Transform parent, StoryBossArt art)
        {
            sphere ??= BossMeshes.Sphere(14, 9, "Manto del pulpo");
            frustum ??= BossMeshes.Frustum(0.78f, 9, "Tentáculo del pulpo");
            var root = new GameObject("GiantOctopus", typeof(OctopusModel));
            root.transform.SetParent(parent, false);
            var model = root.GetComponent<OctopusModel>();
            model.Build(art);
            root.SetActive(false);
            return model;
        }

        private void Build(StoryBossArt art)
        {
            body = Joint(transform, "Cuerpo", Vector3.zero);
            mantle = Joint(body, "Manto", new Vector3(0f, 3.4f, -0.6f));
            Piece(mantle, "Piel", sphere, art.octopusSkin, Vector3.zero, new Vector3(3.4f, 4.1f, 3.1f), Vector3.zero);
            Piece(body, "Cabeza", sphere, art.octopusSkin, new Vector3(0f, 1.2f, 1.4f), new Vector3(3f, 2.1f, 2.3f), Vector3.zero);
            var random = new System.Random(86);
            for (int i = 0; i < 14; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 1.6f - Mathf.PI * 0.3f;
                float h = (float)random.NextDouble() * 1.6f - 0.2f;
                var direction = new Vector3(Mathf.Sin(a), h / 2.2f, Mathf.Cos(a)).normalized;
                var local = Vector3.Scale(direction, new Vector3(3.3f, 4f, 3f));
                float size = 0.35f + (float)random.NextDouble() * 0.45f;
                Piece(mantle, "Mancha", sphere, art.octopusSpots, local, new Vector3(size, size * 0.9f, size),
                    Quaternion.LookRotation(direction).eulerAngles).localScale = new Vector3(size, size, 0.12f);
            }
            eyes = new Renderer[2];
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = Piece(body, "Ojo", sphere, art.octopusEyes, new Vector3(side * 1.15f, 1.85f, 3.15f), Vector3.one * 0.62f, Vector3.zero);
                eyes[side < 0 ? 0 : 1] = eye.GetComponent<Renderer>();
                Piece(body, "Pupila", sphere, art.octopusBrow, new Vector3(side * 1.15f, 1.8f, 3.72f), new Vector3(0.5f, 0.13f, 0.1f), Vector3.zero);
                Piece(body, "Ceño", sphere, art.octopusBrow, new Vector3(side * 1.05f, 2.55f, 3.25f), new Vector3(0.95f, 0.2f, 0.32f),
                    new Vector3(0f, 0f, side * 24f));
            }
            Piece(body, "Boca", sphere, art.octopusBrow, new Vector3(0f, 0.55f, 3.3f), new Vector3(0.75f, 0.28f, 0.25f), Vector3.zero);
            eyeBlock = new MaterialPropertyBlock();

            for (int i = 0; i < arms.Length; i++)
            {
                bool attack = i < AttackArms;
                float around = attack ? (i - 1) * 0.55f : Mathf.PI * (0.55f + (i - AttackArms) * 0.22f) * (i % 2 == 0 ? 1f : -1f);
                var rootPosition = attack ? new Vector3((i - 1) * 2.3f, 0.3f, 2.4f) : new Vector3(Mathf.Sin(around) * 3f, 0.2f, Mathf.Cos(around) * 2.6f);
                arms[i] = BuildArm(art, rootPosition, attack ? 2.2f : 1.45f, attack ? 0.72f : 0.55f);
                arms[i].Yaw = attack ? 0f : around * Mathf.Rad2Deg;
                arms[i].Phase = i * 1.37f;
            }
            foreach (var renderer in GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        private Arm BuildArm(StoryBossArt art, Vector3 position, float length, float radius)
        {
            var arm = new Arm { Root = Joint(body, "Tentáculo", position) };
            var parent = arm.Root;
            for (int s = 0; s < Segments; s++)
            {
                var joint = Joint(parent, "Tramo", s == 0 ? Vector3.zero : Vector3.forward * length);
                float r = radius * Mathf.Pow(0.82f, s);
                Piece(joint, "Piel", frustum, art.octopusSkin, Vector3.zero, new Vector3(r, r, length * 1.04f), Vector3.zero);
                Piece(joint, "Ventosa", sphere, art.octopusSuckers, new Vector3(0f, -r * 0.85f, length * 0.45f),
                    new Vector3(r * 0.55f, r * 0.22f, r * 0.55f), Vector3.zero);
                arm.Joints[s] = joint;
                parent = joint;
            }
            return arm;
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private static Transform Piece(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale, Vector3 euler)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            part.localRotation = Quaternion.Euler(euler);
            part.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        internal void Flinch() => flinch = 1f;

        internal void Apply(StoryBossState state, float enterSeconds, float dt)
        {
            bool visible = state.IsVisible;
            if (gameObject.activeSelf != visible)
                gameObject.SetActive(visible);
            if (!visible)
            {
                sink = SinkDepth;
                return;
            }
            clock += dt;
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 2.5f);
            float targetSink = state.Phase switch
            {
                BossPhase.Entering => SinkDepth * (1f - Mathf.SmoothStep(0f, 1f, state.PhaseTime / enterSeconds)),
                BossPhase.Defeated => SinkDepth * Mathf.Clamp01(state.PhaseTime / 2.6f),
                BossPhase.Retreating => SinkDepth * Mathf.Clamp01(state.PhaseTime / 2.8f),
                _ => 0f
            };
            sink = state.Phase == BossPhase.Entering ? targetSink : Mathf.Lerp(sink, targetSink, 1f - Mathf.Exp(-10f * dt));
            var heading = state.Heading;
            var forward = heading * Vector3.forward;
            var position = state.Anchor + forward * BodyBehind + Vector3.down * sink;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(-forward));
            float breath = Mathf.Sin(clock * 1.7f);
            mantle.localScale = new Vector3(1f + breath * 0.03f, 1f - breath * 0.025f + flinch * 0.06f, 1f + breath * 0.03f);
            mantle.localRotation = Quaternion.Euler(-12f - flinch * 18f + (state.Phase == BossPhase.Defeated ? 30f : 0f), 0f,
                Mathf.Sin(clock * 0.9f) * 4f);
            body.localPosition = new Vector3(0f, Mathf.Sin(clock * 1.3f) * 0.25f, -flinch * 0.8f);

            float glow = state.Phase == BossPhase.Defeated ? 0.1f : 1f + 0.35f * Mathf.Sin(clock * 5f) + flinch;
            eyeBlock.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.1f) * (2.2f * glow));
            for (int i = 0; i < eyes.Length; i++)
                eyes[i].SetPropertyBlock(eyeBlock);

            for (int i = 0; i < arms.Length; i++)
                PoseArm(arms[i], i, state, dt);
        }

        private void PoseArm(Arm arm, int index, StoryBossState state, float dt)
        {
            bool attackArm = index < AttackArms;
            int lane = attackArm ? (index == 0 ? 2 : index == 2 ? 0 : 1) : -1;
            bool striking = attackArm && state.IsFighting && (state.AttackMask & 1 << lane) != 0;
            float lift = striking && state.AttackStage == 1 ? Mathf.SmoothStep(0f, 1f, state.AttackProgress) : 0f;
            float slam = striking && state.AttackStage == 2 ? 1f : 0f;
            float speed = slam > arm.Slam ? 22f : 5f;
            arm.Lift = Mathf.Lerp(arm.Lift, lift, 1f - Mathf.Exp(-8f * dt));
            arm.Slam = Mathf.Lerp(arm.Slam, slam, 1f - Mathf.Exp(-speed * dt));

            float yaw = arm.Yaw;
            if (attackArm)
            {
                // El tentáculo apunta al final de su carril, hacia la balsa (el modelo mira a la balsa).
                float side = (1 - lane) * state.Width / 3f;
                var target = new Vector3(side, 0f, 16f + BodyBehind) - arm.Root.localPosition;
                yaw = Mathf.Atan2(target.x, target.z) * Mathf.Rad2Deg;
            }
            float idlePitch = attackArm ? -38f : -24f;
            float rootPitch = Mathf.Lerp(Mathf.Lerp(idlePitch, -78f, arm.Lift), 3f, arm.Slam);
            arm.Root.localRotation = Quaternion.Euler(rootPitch + Mathf.Sin(clock * 1.4f + arm.Phase) * 6f * (1f - arm.Slam),
                yaw + Mathf.Sin(clock * 0.8f + arm.Phase) * 10f * (1f - arm.Slam), 0f);
            for (int s = 1; s < Segments; s++)
            {
                float wave = Mathf.Sin(clock * 2.3f - s * 0.65f + arm.Phase);
                float curl = Mathf.Lerp(attackArm ? 9f : 13f, attackArm ? -6f : 13f, arm.Lift) + wave * 9f;
                curl = Mathf.Lerp(curl, wave * 1.5f, arm.Slam);
                arm.Joints[s].localRotation = Quaternion.Euler(curl, Mathf.Sin(clock * 1.9f - s * 0.5f + arm.Phase) * 7f * (1f - arm.Slam), 0f);
            }
        }
    }
}
