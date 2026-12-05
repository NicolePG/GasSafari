using System;
using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.Modes
{
    // Balsa Chocona (docs/06 §1, M10-02): avisa cuando esta balsa choca con otra y guarda la velocidad del paso de física
    // anterior (en OnCollisionEnter la del Rigidbody ya es la de después del choque).
    [RequireComponent(typeof(RaftController))]
    public class RaftBumper : MonoBehaviour
    {
        private Rigidbody rb;

        public RaftController Raft { get; private set; }
        public Vector3 LastVelocity { get; private set; }

        // Esta balsa, la otra y la dirección del choque (de esta hacia la otra, horizontal).
        public event Action<RaftBumper, RaftBumper, Vector3> Bumped;

        private void Awake()
        {
            Raft = GetComponent<RaftController>();
            rb = Raft.Body;
        }

        private void FixedUpdate()
        {
            if (rb != null)
                LastVelocity = rb.velocity;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.rigidbody == null)
                return;
            var other = collision.rigidbody.GetComponent<RaftBumper>();
            if (other == null || other == this)
                return;
            var direction = other.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f)
                return;
            Bumped?.Invoke(this, other, direction.normalized);
        }
    }
}
