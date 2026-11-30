using GasSafari.Audio;
using GasSafari.Core;
using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.Hazards
{
    // H07 Caja rompible (docs/05): frena a la balsa y se rompe con el Rugido (IBreakable, etiqueta Fragile) o con un
    // impacto mayor a 20 (impulso del choque en N·s, misma unidad que los golpes de docs/05).
    public class BreakableCrate : HazardBase, IBreakable
    {
        private const int DEBRIS = 6;
        private const float DEBRIS_LIFETIME = 2.5f;

        public float ImpactToBreak => Config.Get("impactToBreak", 20f);
        public bool Broken { get; private set; }

        protected override void OnRaftCollision(RaftController raft, Collision collision)
        {
            if (!Broken && collision.impulse.magnitude > ImpactToBreak)
                Break(raft.transform.position);
        }

        protected override void OnRaftCollisionStay(RaftController raft, Collision collision)
        {
            OnRaftCollision(raft, collision);
        }

        public void Break(Vector3 source)
        {
            if (Broken)
                return;
            Broken = true;
            SpawnDebris(source);
            PublishPresentation(HazardCue.Debris, source);
            PlayHazardSound(SoundId.CrateBreak, transform.position);
            gameObject.SetActive(false);
        }

        // Reaparición en un checkpoint: la caja vuelve.
        public void Restore()
        {
            Broken = false;
            gameObject.SetActive(true);
        }

        private void SpawnDebris(Vector3 source)
        {
            var renderer = GetComponentInChildren<MeshRenderer>(true);
            var material = renderer != null ? renderer.sharedMaterial : null;
            for (int i = 0; i < DEBRIS; i++)
            {
                var piece = CreatePiece(material);
                var body = piece.AddComponent<Rigidbody>();
                body.AddExplosionForce(4f, source, 3f, 0.5f, ForceMode.Impulse);
                Destroy(piece, DEBRIS_LIFETIME);
            }
        }

        private GameObject CreatePiece(Material material)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "CrateDebris";
            piece.layer = GameLayers.Ghost;
            piece.transform.position = transform.position + Random.insideUnitSphere * 0.3f + Vector3.up * 0.4f;
            piece.transform.rotation = Random.rotation;
            piece.transform.localScale = Vector3.one * Random.Range(0.18f, 0.3f);
            if (material != null)
                piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            return piece;
        }

        private protected override void OnReplicaEffect(MonoBehaviour runner, HazardCue cue, Vector3 point, float parameter)
        {
            if (cue != HazardCue.Debris)
                return;
            var renderer = GetComponentInChildren<MeshRenderer>(true);
            var material = renderer != null ? renderer.sharedMaterial : null;
            for (int i = 0; i < DEBRIS; i++)
            {
                var piece = CreatePiece(material);
                HazardReplicaMotion.RemoveColliders(piece);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(piece, gameObject.scene);
                var start = piece.transform.position;
                var velocity = (start - point + Vector3.up * 0.5f).normalized * 4f;
                runner.StartCoroutine(HazardReplicaMotion.Move(piece.transform, start, velocity, DEBRIS_LIFETIME,
                    destroy: true, acceleration: Physics.gravity));
            }
        }
    }
}
