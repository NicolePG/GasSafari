using UnityEngine;

namespace GasSafari.Hazards
{
    // Vida y reloj de pelea de un jefe de Historia (PV-86). Sin Unity para poder probarlo en EditMode.
    internal sealed class BossHealth
    {
        internal float Max { get; private set; }
        internal float Current { get; private set; }
        internal float Elapsed { get; private set; }
        internal bool IsDefeated => Max > 0f && Current <= 0f;
        internal float Normalized => Max > 0f ? Mathf.Clamp01(Current / Max) : 0f;

        internal BossHealth(float max)
        {
            Max = Mathf.Max(1f, max);
            Current = Max;
        }

        // Daño realmente aplicado (nunca negativo ni mayor que lo que queda).
        internal float Damage(float amount)
        {
            if (IsDefeated || amount <= 0f)
                return 0f;
            float applied = Mathf.Min(Current, amount);
            Current -= applied;
            return applied;
        }

        // Avanza el reloj de pelea. Verdadero cuando el jefe se cansa sin haber caído (anti soft-lock).
        internal bool Tick(float dt, float giveUpTime)
        {
            if (IsDefeated)
                return false;
            Elapsed += Mathf.Max(0f, dt);
            return Elapsed >= giveUpTime;
        }

        internal void ApplyReplica(float current, float max)
        {
            Max = Mathf.Max(1f, max);
            Current = Mathf.Clamp(current, 0f, Max);
        }
    }

    // Daño en equipo: un acierto cuenta doble si otro animal acertó hace menos de 'window' segundos.
    internal sealed class TeamHitWindow
    {
        private readonly float window;
        private int lastThrower;
        private float lastTime = float.NegativeInfinity;

        internal TeamHitWindow(float window)
        {
            this.window = window;
        }

        internal bool Register(int thrower, float time)
        {
            bool team = lastThrower != thrower && time - lastTime <= window;
            lastThrower = thrower;
            lastTime = time;
            return team;
        }
    }
}
