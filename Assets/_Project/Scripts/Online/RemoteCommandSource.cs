using GasSafari.Input;
using UnityEngine;

namespace GasSafari.Online
{
    public sealed class RemoteCommandSource : IPlayerCommandSource
    {
        public const double InputTimeoutSeconds = 0.5;

        private uint lastSequence;
        private double lastReceivedAt;
        private bool hasCommand;

        public PlayerCommand Current { get; private set; }
        public double EstimatedInputTime { get; private set; }

        public bool Accept(uint sequence, PlayerCommand command, double receivedAt, double rttSeconds)
        {
            if (hasCommand && unchecked((int)(sequence - lastSequence)) <= 0)
                return false;

            command.SeatMove = ClampAxis(command.SeatMove);
            command.Aim = ClampAxis(command.Aim);
            command.Swim = Vector2.ClampMagnitude(
                new Vector2(ClampAxis(command.Swim.x), ClampAxis(command.Swim.y)), 1f);
            if ((uint)command.Ping > (uint)PingType.TurnRight)
                command.Ping = default;

            hasCommand = true;
            lastSequence = sequence;
            lastReceivedAt = receivedAt;
            EstimatedInputTime = receivedAt - rttSeconds * 0.5;
            Current = command;
            return true;
        }

        public void Expire(double serverTime)
        {
            if (hasCommand && serverTime - lastReceivedAt >= InputTimeoutSeconds)
                ClearHeldInput();
        }

        public void ClearHeldInput()
        {
            Current = new PlayerCommand
            {
                FartPresses = Current.FartPresses,
                AbilityPresses = Current.AbilityPresses,
                JumpPresses = Current.JumpPresses
            };
        }

        private static float ClampAxis(float value) =>
            float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Clamp(value, -1f, 1f);
    }
}
