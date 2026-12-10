using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using UnityEngine;

namespace GasSafari.Raft
{
    // Frena antes del contacto sin cambiar las colisiones del casco ni la flotación.
    internal sealed class RaftAbilityMotion
    {
        private const float Skin = 0.04f;
        private const float WaterMargin = 0.25f;
        private const float LaunchWaterMargin = 1f;
        private const float WaterStep = 0.2f;
        // PV-86: el Súper Pedo con bonificación de SYNC sube a más de 8 m; la sonda normal del cauce (8 m) no veía el agua,
        // tomaba la balsa por fuera del cauce, la frenaba en seco en el aire y la dejaba caer de plano (vuelco). En el aire
        // se busca el agua hasta 30 m más abajo. Decisión provisional, pendiente de playtest.
        private const float AirWaterDepth = 30f;
        private readonly Rigidbody body;
        private readonly RaftBuoyancy buoyancy;
        private readonly RaycastHit[] gaps = new RaycastHit[8];
        private readonly Vector3[] impulses = new Vector3[GameSession.MAX_PLAYERS * 2];
        private readonly Vector3[] points = new Vector3[GameSession.MAX_PLAYERS * 2];
        private int pending;
        private float remaining;
        private float launchRemaining;
        private bool launchQueued;
        private bool waitingForLanding;
        private Vector3 launchVelocity;
        private Vector3 lastWet;
        private bool hasLastWet;

        public RaftChannelBounds Channel { get; set; }
        public bool GuardCourseWater { get; set; }

        public RaftAbilityMotion(Rigidbody body, RaftBuoyancy buoyancy)
        {
            this.body = body;
            this.buoyancy = buoyancy;
        }

        public void Protect(float seconds) => remaining = Mathf.Max(remaining, seconds);

        public void QueueLaunch(Vector3 velocity)
        {
            launchQueued = true;
            launchVelocity = velocity;
            waitingForLanding = buoyancy != null;
            launchRemaining = Mathf.Max(1f, 2f * Mathf.Max(0f, velocity.y) / Mathf.Max(1f, Physics.gravity.magnitude)) + 1f;
        }

        public void Reset()
        {
            pending = 0;
            remaining = 0f;
            launchRemaining = 0f;
            launchQueued = false;
            waitingForLanding = false;
            hasLastWet = false;
        }

        public void Queue(Vector3 impulse, Vector3 point)
        {
            Protect(0.8f);
            if (pending == impulses.Length)
                return;
            impulses[pending] = impulse;
            points[pending++] = point;
        }

        public void Tick(float dt, float maxWaterSpeed)
        {
            if (body.isKinematic)
            {
                Reset();
                return;
            }

            Vector3 origin = body.position;
            if (Channel != null)
            {
                origin = Channel.Constrain(origin);
                if ((origin - body.position).sqrMagnitude > 1e-8f)
                    body.position = origin;
            }

            bool protectLaunch = launchRemaining > 0f || waitingForLanding && buoyancy.IsAirborne;
            if (remaining <= 0f && !protectLaunch)
            {
                if (Channel != null)
                    LimitChannelVelocity(origin, dt);
                if (GuardCourseWater && buoyancy != null && !buoyancy.IsAirborne)
                    LimitNormalWaterVelocity(origin, dt);
                Reset();
                return;
            }

            remaining -= dt;
            launchRemaining -= dt;
            if (!protectLaunch)
                waitingForLanding = false;

            bool wet = Wet(origin);
            if (wet)
            {
                lastWet = origin;
                hasLastWet = true;
            }
            else if (hasLastWet && (protectLaunch || Flat(origin - lastWet).sqrMagnitude < 4f) && !IsDesignedDrop(origin))
            {
                // Una colisión o una junta puede desplazar el casco después del barrido.
                body.position = new Vector3(lastWet.x, origin.y, lastWet.z);
                body.velocity = Vector3.up * body.velocity.y;
                pending = 0;
                launchQueued = false;
                return;
            }
            else
            {
                hasLastWet = false;
            }

            Vector3 delta = Vector3.zero;
            for (int i = 0; i < pending; i++)
                delta += impulses[i] / body.mass;
            bool launching = launchQueued;
            launchQueued = false;
            Vector3 velocity = launching ? launchVelocity : body.velocity;
            if (Channel != null)
            {
                var confined = Channel.LimitVelocity(origin, velocity + delta, dt) - delta;
                if (!launching && (confined - velocity).sqrMagnitude > 1e-8f)
                    body.velocity = confined;
                velocity = confined;
            }
            Vector3 intended = Flat(velocity + delta);
            float speed = intended.magnitude;
            if (speed > 0.001f)
            {
                Vector3 direction = intended / speed;
                float maxSpeed = !launching && buoyancy != null && !buoyancy.IsAirborne && maxWaterSpeed > 0f
                    ? maxWaterSpeed : speed;
                float distance = Mathf.Min(speed, maxSpeed) * dt;
                float free = FreeDistance(origin, direction, distance, wet, protectLaunch ? LaunchWaterMargin : WaterMargin);
                if (protectLaunch)
                    free = Mathf.Min(free, LaunchClearance(direction, distance, velocity.y * dt));
                if (free < speed * dt - 0.0001f)
                {
                    float scale = Mathf.Clamp01(free / (speed * dt));
                    velocity = direction * (free / dt) - Flat(delta) * scale + Vector3.up * velocity.y;
                    SetVelocity(velocity, launching);
                    ApplyPending(scale);
                    return;
                }
            }
            if (launching)
                SetVelocity(velocity, launching);
            ApplyPending(1f);
        }

        private void LimitChannelVelocity(Vector3 origin, float dt)
        {
            var velocity = body.velocity;
            var confined = Channel.LimitVelocity(origin, velocity, dt);
            if ((confined - velocity).sqrMagnitude > 1e-8f)
                body.velocity = confined;
        }

        private void LimitNormalWaterVelocity(Vector3 origin, float dt)
        {
            var velocity = body.velocity;
            var horizontal = Flat(velocity);
            float speed = horizontal.magnitude;
            if (speed <= 0.001f || !WaterSurface.HasChannelWater(origin))
                return;
            var direction = horizontal / speed;
            float distance = speed * dt;
            float free = WaterClearance(origin, direction, distance, WaterMargin);
            if (free < distance)
                body.velocity = direction * (free / dt) + Vector3.up * velocity.y;
        }

        private void SetVelocity(Vector3 velocity, bool launching)
        {
            if (launching)
                body.AddForce(velocity - body.velocity, ForceMode.VelocityChange);
            else
                body.velocity = velocity;
        }

        private float LaunchClearance(Vector3 direction, float distance, float verticalTravel)
        {
            var travel = direction * distance + Vector3.up * verticalTravel;
            float length = travel.magnitude;
            if (body.SweepTest(travel / length, out RaycastHit hit, length + Skin, QueryTriggerInteraction.Ignore) &&
                hit.collider.gameObject.layer != GameLayers.Water && Mathf.Abs(hit.normal.y) < 0.6f)
                return distance * Mathf.Clamp01((hit.distance - Skin) / length);
            return distance;
        }

        private float FreeDistance(Vector3 origin, Vector3 direction, float distance, bool wet, float waterMargin)
        {
            if (body.SweepTest(direction, out RaycastHit hit, distance + Skin, QueryTriggerInteraction.Ignore) &&
                hit.collider.gameObject.layer != GameLayers.Water &&
                Vector3.Dot(direction, hit.normal) < -0.15f)
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - Skin));

            return wet && distance > 0f ? WaterClearance(origin, direction, distance, waterMargin) : distance;
        }

        private float WaterClearance(Vector3 origin, Vector3 direction, float distance, float waterMargin)
        {

            int samples = Mathf.CeilToInt((distance + waterMargin) / WaterStep);
            float valid = 0f;
            for (int i = 1; i <= samples; i++)
            {
                float sample = (distance + waterMargin) * i / samples;
                Vector3 next = origin + direction * sample;
                if (Wet(next) || IsDesignedDrop(next))
                {
                    valid = sample;
                    continue;
                }

                for (int pass = 0; pass < 5; pass++)
                {
                    float middle = (valid + sample) * 0.5f;
                    if (Wet(origin + direction * middle))
                        valid = middle;
                    else
                        sample = middle;
                }
                return Mathf.Min(distance, Mathf.Max(0f, valid - waterMargin));
            }
            return distance;
        }

        private bool Wet(Vector3 at) => buoyancy != null && buoyancy.IsAirborne
            ? WaterSurface.HasChannelWater(at, AirWaterDepth) : WaterSurface.HasChannelWater(at);

        private bool IsDesignedDrop(Vector3 at)
        {
            int mask = (1 << GameLayers.Hazard) | (1 << GameLayers.Trigger);
            int count = Physics.RaycastNonAlloc(at + Vector3.up * 2f, Vector3.down, gaps, 60f,
                mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (gaps[i].collider.TryGetComponent<Abyss>(out _))
                    return true;
            return false;
        }

        private void ApplyPending(float scale)
        {
            if (scale > 0f)
                for (int i = 0; i < pending; i++)
                    body.AddForceAtPosition(impulses[i] * scale, points[i], ForceMode.Impulse);
            pending = 0;
        }

        private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0f, value.z);
    }
}
