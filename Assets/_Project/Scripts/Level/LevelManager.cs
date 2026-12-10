using System;
using System.Collections.Generic;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.UI;
using UnityEngine;

namespace GasSafari.Level
{
    public enum LevelState
    {
        Intro,
        Countdown,
        Running,
        Respawning,
        Finished,
        Results
    }

    // Máquina de estados del nivel (docs/10 §5): Intro → Countdown → Running → Respawning → Finished → Results.
    // La pausa se superpone con IsPaused. Antes de Running la balsa no recibe corriente ni comandos.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(LevelTimer))]
    public class LevelManager : MonoBehaviour
    {
        private const int COUNTDOWN_START = 3;

        [SerializeField] private LevelData data;
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private RaftSpawner spawner;
        [SerializeField] private FinishGate finishGate;
        [SerializeField] private CheckpointSystem checkpoints;
        [Tooltip("Duración de la introducción antes de la cuenta; la cámara puede terminarla antes con SkipIntro")]
        [SerializeField] private float introDuration;
        [Tooltip("Segundos entre cruzar la meta y la pantalla de resultados")]
        [SerializeField] private float finishDelay = 2f;

        private readonly LevelCountdown countdown = new LevelCountdown();
        private LevelTimer timer;
        private RaftFlowReceiver flow;
        private float stateTimer;
        private bool hasBegun;
        private bool online;
        private bool replica;
        private int replicaCountdown = -1;
        private StoryPlayer narrative;
        private Func<bool> waitForNarrative;

        public static LevelManager Current { get; private set; }

        public LevelData Data => data;
        internal FinishGate FinishGate => finishGate;
        internal CheckpointSystem Checkpoints => checkpoints;
        public RaftSpawner Spawner => spawner;
        // Begin ya creó la balsa (un modo puede llamarlo antes de Start con otros jugadores, como Carrera por Equipos).
        public bool HasBegun => hasBegun;
        // false: llegar a la meta no avisa a GameEvents (estadísticas y logros de terminar un nivel). Carrera por Equipos.
        public bool CountsAsLevelFinish { get; set; } = true;
        public LevelState State { get; private set; }
        public bool IsPaused { get; private set; }
        public RaftController Raft => spawner.Raft;
        public LevelTimer Timer => timer;
        // 3, 2, 1 y 0 = ¡YA!; -1 fuera de la cuenta.
        public int CountdownValue => replica ? replicaCountdown : countdown.Value;
        public bool IsReplica => replica;
        internal bool HasNarrative { get; private set; }
        internal CrocodileEncounter Crocodiles { get; private set; }
        internal StoryBossEncounter StoryBoss { get; private set; }
        internal DefeatWatch Defeat { get; private set; }
        internal event Action Began;
        public IReadOnlyList<PlayerAvatar> Avatars => spawner.Avatars;

        public event Action<LevelState> StateChanged;
        public event Action<int> CountdownTick;
        public event Action<bool> PausedChanged;
        // Tiempo total con penalizaciones.
        public event Action<float> Finished;

        private void Awake()
        {
            Current = this;
            timer = GetComponent<LevelTimer>();
        }

        private void Start()
        {
            if (!hasBegun && !online)
                Begin(Services.IsReady ? Services.Session.Players : Array.Empty<PlayerSlot>());
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            if (Current == this)
                Current = null;
            Unsubscribe();
        }

        public void Configure(LevelData levelData, BalanceConfig balanceConfig, RaftSpawner levelSpawner,
            FinishGate gate, CheckpointSystem checkpointSystem)
        {
            data = levelData;
            balance = balanceConfig;
            spawner = levelSpawner;
            finishGate = gate;
            checkpoints = checkpointSystem;
        }

        // Crea la balsa y deja el nivel en Intro. Start lo llama solo con los jugadores de la sesión.
        public void Begin(IReadOnlyList<PlayerSlot> slots)
        {
            spawner.Spawn(slots);
            BeginPrepared();
        }

        internal void PrepareOnline(bool isReplica)
        {
            online = true;
            replica = isReplica;
        }

        internal void BeginPrepared()
        {
            hasBegun = true;
            Subscribe();
            // Música del nivel con sus capas (docs/08 §5).
            if (data != null && Services.IsReady && Services.Music != null)
                Services.Music.PlayLevel(data.musicId, data.isBoss);
            flow = spawner.Raft.GetComponent<RaftFlowReceiver>();
            timer.ResetTimer();
            SetFrozen(true);
            stateTimer = introDuration;
            SetState(LevelState.Intro);
            if (!online && LevelFlow.InGameFlow && StoryFlow.StartsWithIntro(data))
                PlayNarrative(null, false);
            BindCrocodiles();
            Began?.Invoke();
        }

        internal void BindCrocodiles()
        {
            if (Defeat == null)
                Defeat = DefeatWatch.Attach(this);
            BindStoryBoss();
            if (Crocodiles != null || data == null || data.FirstCheckpointCrocodiles < 2 ||
                Services.Session?.RunMode != ProgressionRules.MODE_STORY || (online && !balance.onlineCheckpointCrocodiles))
                return;
            Crocodiles = gameObject.AddComponent<CrocodileEncounter>();
            Crocodiles.Bind(this, balance, data.FirstCheckpointCrocodiles);
        }

        // Pulpo o dragón de Historia en la antepenúltima marca (PV-86). En línea, onlineStoryBosses es la bandera de corte.
        private void BindStoryBoss()
        {
            if (StoryBoss != null || data == null || data.StoryBoss == StoryBossKind.None || data.StoryBossHealth <= 0f ||
                Services.Session?.RunMode != ProgressionRules.MODE_STORY || (online && !balance.onlineStoryBosses))
                return;
            StoryBoss = StoryBossEncounter.Attach(this, balance, data);
        }

        internal void HoldCountdown(Func<bool> shouldWait) => waitForNarrative = shouldWait;

        internal void PlayNarrative(Action finished, bool inNetworkRound)
        {
            HasNarrative = true;
            narrative = StoryFlow.PlayStart(finished, inNetworkRound);
        }

        internal void CloseNarrative() => narrative?.Skip();

        internal void ApplyReplicaState(LevelState state, float total, int countdownValue)
        {
            timer.ApplyReplicaTime(total);
            if (State != state)
            {
                if (State == LevelState.Countdown && state == LevelState.Running)
                    CountdownTick?.Invoke(0);
                SetState(state);
            }
            if (replicaCountdown == countdownValue)
                return;
            replicaCountdown = countdownValue;
            if (countdownValue >= 0)
                CountdownTick?.Invoke(countdownValue);
        }

        private void Subscribe()
        {
            finishGate.Crossed += OnFinishCrossed;
            GameEvents.OnRespawn += OnRespawned;
            if (checkpoints != null)
                checkpoints.RespawnStarted += OnRespawnStarted;
        }

        private void Unsubscribe()
        {
            if (finishGate != null)
                finishGate.Crossed -= OnFinishCrossed;
            GameEvents.OnRespawn -= OnRespawned;
            if (checkpoints != null)
                checkpoints.RespawnStarted -= OnRespawnStarted;
        }

        public void SkipIntro()
        {
            if (State == LevelState.Intro)
                stateTimer = 0f;
        }

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused)
                return;
            IsPaused = paused;
            spawner.SetInputLocked(paused || State != LevelState.Running && State != LevelState.Respawning);
            PausedChanged?.Invoke(paused);
        }

        private void Update()
        {
            if (!hasBegun || IsPaused || replica)
                return;

            switch (State)
            {
                case LevelState.Intro:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f && !(waitForNarrative?.Invoke() ?? false) &&
                        (narrative == null || !narrative.IsPlaying))
                        StartCountdown();
                    break;
                case LevelState.Countdown:
                    UpdateCountdown();
                    break;
                case LevelState.Finished:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                        SetState(LevelState.Results);
                    break;
            }
        }

        private void StartCountdown()
        {
            countdown.Start(COUNTDOWN_START, balance.pingCountdownStep);
            SetState(LevelState.Countdown);
            CountdownTick?.Invoke(countdown.Value);
        }

        private void UpdateCountdown()
        {
            if (!countdown.Advance(Time.deltaTime))
                return;

            CountdownTick?.Invoke(countdown.Value);
            if (countdown.Value > 0)
                return;

            countdown.Stop();
            SetFrozen(false);
            timer.StartTimer();
            SetState(LevelState.Running);
        }

        private void OnFinishCrossed(RaftController who)
        {
            if (who != spawner.Raft)
                return;
            EndRun();
        }

        // Termina la carrera sin cruzar la meta (Infinito: al hundirse por última vez). Igual que llegar a la meta.
        public void EndRun()
        {
            if (State != LevelState.Running && State != LevelState.Respawning)
                return;

            timer.StopTimer();
            spawner.SetInputLocked(true);
            stateTimer = finishDelay;
            SetState(LevelState.Finished);
            Finished?.Invoke(timer.Total);
            if (CountsAsLevelFinish)
                GameEvents.RaiseLevelFinished(timer.Total);
        }

        private void OnRespawnStarted()
        {
            if (State == LevelState.Running)
                SetState(LevelState.Respawning);
        }

        private void OnRespawned()
        {
            if (State == LevelState.Respawning)
                SetState(LevelState.Running);
        }

        // Antes de la salida: sin comandos y sin corriente.
        private void SetFrozen(bool frozen)
        {
            spawner.SetInputLocked(frozen);
            if (flow != null)
                flow.enabled = !frozen;
        }

        private void SetState(LevelState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
