using GasSafari.Raft;
using GasSafari.VFX;
using UnityEngine;

namespace GasSafari.Abilities
{
    // Galope Turbo de Marty (docs/03): impulso en la dirección de su empuje y menos arrastre en el agua.
    [CreateAssetMenu(menuName = "Gas Safari/Abilities/Gallop", fileName = "Gallop")]
    public class GallopAbility : AbilityBase
    {
        public float impulse;
        [Tooltip("Multiplica waterDrag mientras dura")] public float waterDragMultiplier;
        [Tooltip("Segundos")] public float duration;

        public override bool CanActivate(AbilityContext context) => context.Raft != null;

        // Sin costo de gas.
        public override void Activate(AbilityContext context)
        {
            var push = context.Thruster.ThrustDirection * impulse;
            context.Raft.ApplyAbilityImpulse(push, context.Raft.SeatThrustPoint(context.Seat.WorldPoint));
            context.Raft.ProtectAbilityMotion(duration);
            context.Effects.ScaleWaterDrag(waterDragMultiplier, duration);
            PlayWake(context.Raft);
        }

        internal void PlayWake(RaftController raft) => GallopWake.Play(raft, duration);
    }
}
