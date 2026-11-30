using GasSafari.Core;
using GasSafari.Level;
using TMPro;
using UnityEngine;

namespace GasSafari.UI
{
    // Arriba a la derecha (docs/07 §3): mangos dorados del nivel y checkpoint actual.
    public class HudProgress : MonoBehaviour
    {
        private const string GOLDEN_MANGO_ID = "P07";

        [SerializeField] private TMP_Text mangoText;
        [SerializeField] private TMP_Text checkpointText;

        private UIStrings strings;
        private CheckpointSystem checkpoints;
        private int mangoTotal;
        private int mangos;
        private int replicaCheckpoint = -1;
        private int replicaCheckpointTotal;

        public int Mangos => mangos;
        internal int CheckpointIndex => replicaCheckpoint >= 0 ? replicaCheckpoint : checkpoints?.CurrentIndex ?? 0;

        public void Bind(LevelManager level, CheckpointSystem checkpointSystem, UIStrings uiStrings)
        {
            strings = uiStrings;
            checkpoints = checkpointSystem;
            mangoTotal = level.Data != null ? level.Data.mangoCount : 3;
            GameEvents.OnPowerUp += OnPowerUp;
            GameEvents.OnCheckpoint += OnCheckpoint;
            RefreshMangos();
            RefreshCheckpoint();
        }

        private void OnDestroy()
        {
            GameEvents.OnPowerUp -= OnPowerUp;
            GameEvents.OnCheckpoint -= OnCheckpoint;
        }

        private void OnPowerUp(PowerUps.PowerUpData data, Characters.PlayerAvatar taker)
        {
            if (data.id != GOLDEN_MANGO_ID)
                return;
            mangos++;
            RefreshMangos();
        }

        private void OnCheckpoint(int index) => RefreshCheckpoint();

        internal void ApplyReplicaProgress(int index, int total, int collected)
        {
            if (mangos != collected)
            {
                mangos = collected;
                RefreshMangos();
            }
            if (replicaCheckpoint == index && replicaCheckpointTotal == total)
                return;
            if (replicaCheckpoint >= 0 && replicaCheckpoint < index)
                GameEvents.RaiseCheckpoint(index);
            replicaCheckpoint = index;
            replicaCheckpointTotal = total;
            RefreshCheckpoint();
        }

        private void RefreshMangos()
        {
            mangoText.SetText(strings.Get("hud.mangos"), mangos, mangoTotal);
        }

        private void RefreshCheckpoint()
        {
            if (replicaCheckpoint >= 0)
            {
                checkpointText.SetText(strings.Get("hud.checkpoint_progress"), replicaCheckpoint, replicaCheckpointTotal);
                return;
            }
            if (checkpoints == null || checkpoints.Active.Count == 0)
                return;
            checkpointText.SetText(strings.Get("hud.checkpoint_progress"), checkpoints.CurrentIndex, checkpoints.Active.Count - 1);
        }
    }
}
