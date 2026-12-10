using System;
using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Level;
using UnityEngine;

namespace GasSafari.Raft
{
    // Cuerpo físico de la balsa (docs/02 §1). Toda fuerza externa entra por ApplyThrust.
    [RequireComponent(typeof(Rigidbody))]
    public class RaftController : MonoBehaviour
    {
        private struct WeightPoint
        {
            public Transform Point;
            public float Weight;
        }

        [SerializeField] private BalanceConfig balance;

        private static readonly List<RaftController> ActiveRafts = new List<RaftController>();

        private readonly List<WeightPoint> weights = new List<WeightPoint>();
        private Rigidbody rb;
        private RaftAbilityMotion abilityMotion;
        private float radiusOverride;
        private float crewShieldUntil;
        private float crewShieldAirUntil;
        private float crewLaunchAt = float.NegativeInfinity;

        // PV-86 TAREA 6: el impulso del Súper Pedo y de las habilidades va a la balsa, pero el salto terminaba en un
        // aterrizaje torcido o en un choque que tiraba al agua a los no agarrados: el equipo salía volando por su propio
        // empuje. Desde el despegue hasta poco después de aterrizar, la tripulación no cae por choques ni aterrizajes.
        private const float LaunchShieldSeconds = 0.6f;
        private const float LaunchShieldMaxAir = 4f;
        // 1,5 s: tras un salto alto (Súper Pedo con SYNC, ~9 m) el cabeceo del amerizaje llega a ~70° a los 0,9 s.
        private const float LandingShieldSeconds = 1.5f;
        private const float AbilityShieldExtra = 0.4f;
        // Un "aterrizaje" en las primeras décimas tras el despegue es el casco que aún roza el agua: no gasta el salto.
        private const float LaunchSettleSeconds = 0.3f;

        // La tripulación no cae por choques, aterrizajes ni vuelcos (sí por peligros que empujan a los animales).
        public bool CrewShielded => Time.time < crewShieldUntil || Time.time < crewShieldAirUntil;

        // Balsas activas (una, o varias en Carrera por Equipos): las leen los avisos por cercanía de los obstáculos.
        public static IReadOnlyList<RaftController> Active => ActiveRafts;
        public Rigidbody Body => rb;
        public RaftBuoyancy Buoyancy { get; private set; }
        public RaftEffects Effects { get; private set; }
        public BalanceConfig Balance => balance;
        // Radio del borde donde se sientan los animales: el de BalanceConfig o el de una mini balsa de Fiesta (docs/06 §1).
        public float Radius => radiusOverride > 0f ? radiusOverride : balance.raftRadius;
        public float OnboardWeight { get; private set; }
        // 0 anula la inclinación por peso (Dúo Pesado).
        public float WeightTiltScale { get; set; } = 1f;

        // Solo telemetría y pruebas: cada fuerza que entra por ApplyThrust.
        public event Action<Vector3, Vector3, ForceMode> ThrustApplied;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            Buoyancy = GetComponent<RaftBuoyancy>();
            abilityMotion = new RaftAbilityMotion(rb, Buoyancy);
            Effects = GetComponent<RaftEffects>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            // El casco convexo necesita CCD especulativo. El CCD por barrido de Unity solo admite formas primitivas.
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.centerOfMass = balance.centerOfMassOffset;
            UpdateMass();
        }

        // PV-86 TAREA 7: la decoración colorida se arma en toda balsa (local, anfitrión, invitado, bots), salvo las mini.
        private void Start() => RaftDecor.Dress(this);

        private void OnEnable() => ActiveRafts.Add(this);
        private void OnDisable()
        {
            ActiveRafts.Remove(this);
            abilityMotion.Reset();
        }

        public void ApplyThrust(Vector3 force, Vector3 point, ForceMode mode)
        {
            rb.AddForceAtPosition(force, point, mode);
            ThrustApplied?.Invoke(force, point, mode);
        }

        internal void ProtectAbilityMotion(float duration)
        {
            abilityMotion.Protect(duration);
            crewShieldUntil = Mathf.Max(crewShieldUntil, Time.time + duration + AbilityShieldExtra);
        }

        internal void ApplyAbilityImpulse(Vector3 impulse, Vector3 point) => abilityMotion.Queue(impulse, point);

        internal void LaunchWithWaterGuard(Vector3 velocity)
        {
            crewShieldUntil = Mathf.Max(crewShieldUntil, Time.time + LaunchShieldSeconds);
            crewShieldAirUntil = Time.time + LaunchShieldMaxAir;
            crewLaunchAt = Time.time;
            abilityMotion.QueueLaunch(velocity);
            ThrustApplied?.Invoke(velocity - rb.velocity, rb.worldCenterOfMass, ForceMode.VelocityChange);
        }

        internal void ResetProtectedMotion()
        {
            abilityMotion.Reset();
            crewShieldUntil = crewShieldAirUntil = 0f;
        }

        // Aterrizó: si venía de un lanzamiento protegido, la protección dura un poco más (rebote y primer choque).
        internal void Landed()
        {
            if (Time.time >= crewShieldAirUntil || Time.time - crewLaunchAt < LaunchSettleSeconds)
                return;
            crewShieldAirUntil = 0f;
            crewShieldUntil = Mathf.Max(crewShieldUntil, Time.time + LandingShieldSeconds);
        }

        internal void SetChannelBounds(FlowSpline flow, LevelData level)
        {
            abilityMotion.GuardCourseWater = flow != null && level != null;
            abilityMotion.Channel = flow != null && level != null && level.RaftBanksNarrowWidth > 0f
                ? new RaftChannelBounds(flow, level, Radius) : null;
        }

        // Punto de empuje de un pedo: el asiento proyectado en el plano horizontal del centro de masa.
        // Empujar a la altura del asiento creaba un par de cabeceo que volcaba la balsa por la proa a velocidad.
        public Vector3 SeatThrustPoint(Vector3 seatPoint)
        {
            seatPoint.y = rb.worldCenterOfMass.y;
            return seatPoint;
        }

        // Mini balsa individual (Fiesta): radio propio; 0 vuelve al de BalanceConfig.
        public void SetRadius(float radius)
        {
            radiusOverride = radius;
        }

        // Panzazo de Gloria: anula el giro de golpe.
        public void StopRotation()
        {
            rb.angularVelocity = Vector3.zero;
        }

        // Un animal a bordo: suma su peso a la masa e inclina la balsa hacia su asiento.
        public void AddWeight(Transform point, float weight)
        {
            weights.Add(new WeightPoint { Point = point, Weight = weight });
            OnboardWeight += weight;
            UpdateMass();
        }

        public void RemoveWeight(Transform point)
        {
            for (int i = weights.Count - 1; i >= 0; i--)
            {
                if (weights[i].Point != point)
                    continue;
                OnboardWeight -= weights[i].Weight;
                weights.RemoveAt(i);
            }
            UpdateMass();
        }

        private void FixedUpdate()
        {
            abilityMotion.Tick(Time.fixedDeltaTime, balance.maxWaterSpeed);
            // En el aire el peso de los animales cae junto con la balsa: no hay par que inclinarla
            // (si no, una balsa con todos en la popa giraba en cada salto y caía de proa).
            float tilt = Physics.gravity.magnitude * balance.seatTiltFactor * WeightTiltScale;
            if (tilt <= 0f || (Buoyancy != null && Buoyancy.IsAirborne))
                return;
            for (int i = 0; i < weights.Count; i++)
            {
                var w = weights[i];
                rb.AddForceAtPosition(Vector3.down * (w.Weight * tilt), w.Point.position, ForceMode.Force);
            }
        }

        private void UpdateMass()
        {
            rb.mass = balance.raftBaseMass + OnboardWeight;
        }
    }
}
