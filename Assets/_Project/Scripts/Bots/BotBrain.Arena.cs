using GasSafari.Core;
using GasSafari.Input;
using UnityEngine;

namespace GasSafari.Bots
{
    public partial class BotBrain
    {
        public void DriveArena(ref PlayerCommand command, Vector3 heading, float speed, bool allowBlast, float reserve)
        {
            Idle(ref command);
            command.GrabHeld = false;
            command.SuperHeld = false;
            command.AbilityHeld = false;
            puffTimer -= config.decideInterval;

            var raft = seat.Raft;
            var balance = raft.Controller.Balance;
            var velocity = Flatten(raft.Controller.Body.velocity, false);
            float forward = Vector3.Dot(velocity, heading);
            var lateral = velocity - heading * forward;
            var thrust = (heading - lateral * config.lateralDamping).normalized;
            if (thrust.sqrMagnitude <= 0.01f)
            {
                blasting = false;
                return;
            }

            SteerSeat(ref command, raft, thrust);
            float aim = Vector3.SignedAngle(Flatten(seat.InwardDirection), thrust, Vector3.up);
            command.Aim = Mathf.Clamp(-aim / balance.maxAimAngle, -1f, 1f);
            bool ready = Mathf.Abs(aim) <= balance.maxAimAngle + 8f && speed - forward > 0.5f
                && Time.time >= holdFireUntil && !avatar.InputLocked && !thruster.IsCoughing;
            float threshold = blasting ? reserve : config.blastStartGas;
            blasting = ready && allowBlast && gas.Normalized > threshold;
            command.FartHeld = blasting;
            if (blasting || !ready || puffTimer > 0f || gas.Gas < gas.Capacity * reserve + balance.puffCost)
                return;

            source.PressFart();
            var character = avatar.Character;
            float regen = character.regenPerSecond * Services.Session.Difficulty.regenMultiplier;
            puffTimer = Mathf.Max(config.puffCadenceMin, character.regenDelay + balance.puffCost / regen + config.decideInterval);
        }
    }
}
