using GasSafari.Input;

namespace GasSafari.Online
{
    // Los contadores de un dispositivo persisten al entrar a otra partida.
    public sealed class NetworkCommandInput : IPlayerCommandSource, IAvatarBoundSource
    {
        private readonly IPlayerCommandSource source;
        private readonly PlayerCommand baseline;
        private readonly PlayerCommand previous;

        public NetworkCommandInput(IPlayerCommandSource source, PlayerCommand previous = default)
        {
            this.source = source;
            this.previous = previous;
            baseline = source.Current;
        }

        public PlayerCommand Current
        {
            get
            {
                var command = source.Current;
                command.FartPresses = unchecked((byte)(previous.FartPresses + PlayerCommand.NewPresses(command.FartPresses, baseline.FartPresses)));
                command.AbilityPresses = unchecked((byte)(previous.AbilityPresses + PlayerCommand.NewPresses(command.AbilityPresses, baseline.AbilityPresses)));
                command.JumpPresses = unchecked((byte)(previous.JumpPresses + PlayerCommand.NewPresses(command.JumpPresses, baseline.JumpPresses)));
                return command;
            }
        }

        public void Bind(Characters.PlayerAvatar avatar) => (source as IAvatarBoundSource)?.Bind(avatar);
    }
}
