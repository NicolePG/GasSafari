using System;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Raft;
using UnityEngine;

namespace GasSafari.Level
{
    // Derrota (PV-86): si nadie queda a bordo y nadie tiene una forma de volver (ni reaparición automática pendiente, ni
    // reaparición de la balsa en un checkpoint) durante SecondsToLose, se pierde. Una caída normal nunca cuenta: la
    // reaparición automática (4-8 s según dificultad) está pendiente mientras el animal no lleve más de eso en el agua.
    // El relevo de un humano desconectado por un bot tampoco cuenta: el animal sigue en la balsa. Decide el anfitrión.
    internal sealed class DefeatWatch : MonoBehaviour
    {
        internal const float SecondsToLose = 5f;
        // Margen sobre la reaparición automática antes de dar a un animal por perdido.
        private const float RespawnGrace = 2f;
        private const float CheckEvery = 0.25f;

        private LevelManager level;
        private float stranded;
        private float checkIn;
        private bool sawCrew;
        private bool strandedNow;

        internal static bool Showing { get; private set; }
        internal bool IsDefeated { get; private set; }
        // Segundos seguidos sin nadie a bordo ni forma de volver (pruebas).
        internal float StrandedSeconds => stranded;
        internal event Action Defeated;
        // En línea, OnlineStoryRound la cambia por la salida limpia de la sala.
        internal Action ReturnToMenu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Showing = false;

        internal static DefeatWatch Attach(LevelManager manager)
        {
            var watch = manager.gameObject.AddComponent<DefeatWatch>();
            watch.level = manager;
            return watch;
        }

        private void OnDestroy()
        {
            if (IsDefeated)
                Showing = false;
        }

        private void Update()
        {
            // Carrera por Equipos (dos balsas) tiene sus propias reglas.
            if (IsDefeated || level == null || level.IsReplica || level.IsPaused || !level.CountsAsLevelFinish)
                return;
            if (level.State != LevelState.Running)
            {
                stranded = 0f;
                return;
            }
            checkIn -= Time.deltaTime;
            if (checkIn <= 0f)
            {
                checkIn = CheckEvery;
                strandedNow = !CanStillPlay();
            }
            if (strandedNow)
                Advance(Time.deltaTime);
            else
                stranded = 0f;
        }

        private void Advance(float dt)
        {
            stranded += dt;
            if (stranded >= SecondsToLose)
                Lose();
        }

        // Verdadero si alguien sigue a bordo o tiene una vuelta pendiente.
        internal bool CanStillPlay()
        {
            var raft = level.Raft;
            if (raft == null)
                return !sawCrew;
            var checkpoints = level.Checkpoints;
            if (checkpoints != null && checkpoints.IsRaftRespawning(raft))
                return true;
            float respawn = Services.IsReady && Services.Session.Difficulty != null ? Services.Session.Difficulty.autoRespawnTime : 6f;
            bool any = false;
            foreach (var fall in FindObjectsByType<AvatarFall>(FindObjectsSortMode.None))
            {
                if (!fall.gameObject.activeInHierarchy)
                    continue;
                var seat = fall.GetComponent<PlayerSeat>();
                bool seated = seat != null && seat.IsSeated;
                var home = seated ? seat.Raft : fall.HomeRaft;
                if (home == null || home.Controller != raft)
                    continue;
                any = true;
                sawCrew = true;
                // A bordo, o en el agua con la reaparición automática todavía pendiente.
                if (seated || !fall.IsOverboard)
                    return true;
                if (fall.enabled && fall.TimeOverboard < respawn + RespawnGrace)
                    return true;
            }
            return !sawCrew && !any;
        }

        private void Lose()
        {
            IsDefeated = true;
            Showing = true;
            Debug.Log($"PV86DEFEAT {(level.Data != null ? level.Data.id : "?")} nadie a bordo ni reaparición en {SecondsToLose:F0} s");
            Defeated?.Invoke();
        }

        // Invitado: el anfitrión decidió la derrota.
        internal void ApplyReplica(bool defeated)
        {
            if (!defeated || IsDefeated)
                return;
            IsDefeated = true;
            Showing = true;
            Defeated?.Invoke();
        }

        // Pruebas: fuerza la derrota como si se hubiera cumplido la condición.
        internal void ForceDefeat()
        {
            if (!IsDefeated && !level.IsReplica)
                Lose();
        }
    }
}
