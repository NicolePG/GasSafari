using System;
using UnityEngine;

namespace GasSafari.Level
{
    // Une las estadísticas del nivel, el buffer de repetición y el LevelManager: al llegar a Results arma los resultados.
    public class ResultsController : MonoBehaviour
    {
        // Mejor número de estrellas ya logrado en un nivel, -1 si nunca se terminó. Lo conecta ProgressionService (M3-10).
        public static Func<string, int> PreviousBestStars = _ => -1;
        // Guarda el resultado (nivel, resultados, modificadores activos). Lo conecta ProgressionService.
        public static Action<LevelData, LevelResults, bool> Commit = (level, results, modifiers) => { };

        // Modo del nivel en curso (Contrarreloj, Espejo, Modificadores). null = reglas de Historia.
        public static ILevelRunMode ActiveMode { get; set; }

        public static void ResetHooks()
        {
            PreviousBestStars = _ => -1;
            Commit = (level, results, modifiers) => { };
        }

        [SerializeField] private LevelManager level;
        [SerializeField] private LevelStats stats;
        [SerializeField] private ReplayRecorder recorder;

        public LevelResults Results { get; private set; }
        // Para pruebas y repeticiones: el azar de los premios.
        public System.Random Rng { get; set; } = new System.Random();

        public event Action<LevelResults> ResultsReady;

        private void Start()
        {
            if (level.IsReplica)
                return;
            if (level.HasBegun)
                Bind();
            else
                level.Began += Bind;
        }

        private void Bind()
        {
            level.Began -= Bind;
            stats.Bind(level);
            recorder.Bind(level, stats);
            level.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (level != null)
            {
                level.Began -= Bind;
                level.StateChanged -= OnStateChanged;
            }
        }

        internal void ApplyOnlineResults(LevelResults results)
        {
            Results = results;
            ResultsReady?.Invoke(results);
        }

        private void OnStateChanged(LevelState state)
        {
            if (state != LevelState.Results)
                return;

            string id = level.Data != null ? level.Data.id : string.Empty;
            var mode = ActiveMode;
            if (mode != null && !mode.ShowsLevelResults)
                return;
            int previous = mode != null ? mode.PreviousBestStars(id) : PreviousBestStars(id);
            Results = ResultsBuilder.Build(level.Data, level.Timer.Total, stats.Data, previous, recorder.Worst, Rng);
            if (mode != null)
                mode.BuildResults(Results);
            if (level.Data != null)
            {
                if (mode != null)
                    mode.Commit(level.Data, Results);
                else
                    Commit(level.Data, Results, false);
            }
            ResultsReady?.Invoke(Results);
        }
    }
}
