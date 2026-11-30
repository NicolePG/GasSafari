using GasSafari.Input;

namespace GasSafari.Online
{
    // Los contadores de un dispositivo persisten al entrar a otra partida.
    public sealed class NetworkCommandInput : IPlayerCommandSource, IAvatarBoundSource
    {
        private readonly IPlayerCommandSource source;
        private readonly PlayerCommand baseline;

        public NetworkCommandInput(IPlayerCommandSource source)
        {
            this.source = source;
            baseline = source.Current;
        }

        public PlayerCommand Current
        {
            get
            {
                var command = source.Current;
                command.FartPresses = (byte)PlayerCommand.NewPresses(command.FartPresses, baseline.FartPresses);
                command.AbilityPresses = (byte)PlayerCommand.NewPresses(command.AbilityPresses, baseline.AbilityPresses);
                command.JumpPresses = (byte)PlayerCommand.NewPresses(command.JumpPresses, baseline.JumpPresses);
                return command;
            }
        }

        public void Bind(Characters.PlayerAvatar avatar) => (source as IAvatarBoundSource)?.Bind(avatar);
    }
}
