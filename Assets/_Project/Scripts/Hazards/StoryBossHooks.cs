using GasSafari.Characters;

namespace GasSafari.Hazards
{
    // Puntos de contacto del jefe de Historia con la habilidad y los bots (PV-86), sin que estos conozcan al jefe.
    internal static class StoryBossHooks
    {
        internal static StoryBossEncounter Active { get; set; }

        internal static bool Fighting => Active != null && Active.State.IsFighting;
        // El cauce está cerrado por el jefe: los bots no piden reiniciar por atasco.
        internal static bool HoldsTheRaft => Active != null && (Active.BlocksCourse || Active.State.IsVisible);

        internal static bool UseAbility(PlayerAvatar avatar) => Active != null && Active.UseAbility(avatar);

        internal static bool BotWantsAbility(PlayerAvatar avatar) => Active != null && Active.BotWantsAbility(avatar);
    }
}
