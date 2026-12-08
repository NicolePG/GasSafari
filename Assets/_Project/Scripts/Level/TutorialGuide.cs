using GasSafari.Characters;
using GasSafari.Input;

namespace GasSafari.Level
{
    // Reglas del tutorial guiado por pasos (PV-83, docs/07 §8): qué cuenta como empujar, cuándo el jugador está inactivo
    // y qué ayuda extra lleva cada paso. Sin estado de Unity, para probarlo en EditMode.
    public static class TutorialGuide
    {
        // Sin entrada durante este tiempo, el cartel parpadea y la tecla rebota.
        public const float IDLE_SECONDS = 4f;
        // Lo que dura el "¡Bien!" antes de pasar al siguiente paso.
        public const float CELEBRATE_SECONDS = 0.9f;

        public const string STEP_KEY = "tutorial.step";
        public const string GOAL_KEY = "tutorial.goal";
        public const string DONE_KEY = "tutorial.step_done";
        public const string FINAL_TITLE_KEY = "tutorial.final.title";
        public const string FINAL_TEXT_KEY = "tutorial.final.text";

        // Paso 1: cualquier pedo propio cuenta, también la ráfaga de W/↑ en teclado (antes solo el toque de Espacio).
        public static bool CountsAsPush(TutorialCondition condition, FartType type) =>
            condition == TutorialCondition.Puff && (type == FartType.Puff || type == FartType.Blast);

        // Pasos totales: las lecciones de la escena y el final "Llega a la meta".
        public static int StepCount(int lessons) => lessons + 1;

        // Ayuda de equipo: varios humanos empujan cada uno con lo suyo; uno solo con bots sabe que le ayudan.
        public static string CrewHintKey(int humans, int bots)
        {
            if (humans >= 2)
                return "tutorial.crew.humans";
            if (bots >= 1)
                return "tutorial.crew.bots";
            return null;
        }

        // Ayuda del paso: SYNC se explica en una frase; si no, la del equipo.
        public static string HintKey(TutorialCondition condition, int humans, int bots)
        {
            if (condition == TutorialCondition.Sync)
                return "tutorial.sync_hint";
            return CrewHintKey(humans, bots);
        }

        // ¿El jugador tocó algo entre dos comandos?
        public static bool HasInput(in PlayerCommand now, in PlayerCommand before)
        {
            const float DEAD = 0.2f;
            return now.FartHeld || now.HoldHeld || now.GrabHeld || now.SuperHeld || now.AbilityHeld
                   || now.SeatMove > DEAD || now.SeatMove < -DEAD || now.Aim > DEAD || now.Aim < -DEAD
                   || now.Swim.sqrMagnitude > DEAD * DEAD || now.Ping != PingType.None
                   || now.FartPresses != before.FartPresses || now.AbilityPresses != before.AbilityPresses
                   || now.JumpPresses != before.JumpPresses;
        }
    }
}
