using System.Collections;
using System.Collections.Generic;
using GasSafari.Audio;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Raft;
using GasSafari.Team;
using GasSafari.UI;
using UnityEngine;
using UnityEngine.Playables;

namespace GasSafari.Level
{
    // T-0 (docs/04 T-0, docs/07 §8): lleva las lecciones en orden, muestra el cartel de cada una al entrar en su zona,
    // suena "checkpoint" al cumplirla y empieza la siguiente. La lección del Súper Pedo llena el medidor al 100 % en 1 s
    // al entrar en su zona y, al lanzarlo, reproduce la toma de Timeline que sigue a la balsa por encima del muro.
    public class TutorialDirector : MonoBehaviour
    {
        [SerializeField] private TutorialLesson[] lessons = System.Array.Empty<TutorialLesson>();
        [SerializeField] private TutorialCard card;
        [Tooltip("Toma de 2 s del salto del muro (lección 10)")] [SerializeField] private PlayableDirector superFartShot;
        [Tooltip("Cámara de la toma: sigue a la balsa")] [SerializeField] private Cinemachine.CinemachineVirtualCamera shotCamera;
        [Tooltip("s que tarda en llenarse el medidor en la lección 10 (docs/04)")] [SerializeField] private float meterFillTime = 1f;
        [Tooltip("s tras un Súper Pedo fallido antes de volver a llenar el medidor")] [SerializeField] private float refillDelay = 2f;

        private const float FINAL_CARD_SECONDS = 8f;

        private RaftController raft;
        private TeamMeter meter;
        private PingSystem pings;
        private Coroutine filling;
        private float lastSuperFart = -10f;
        private bool shotPlayed;
        private IReadOnlyList<PlayerAvatar> avatars;
        private PlayerCommand[] lastCommands = System.Array.Empty<PlayerCommand>();
        private TutorialIdleTimer idle;
        private float finalShown = -1f;

        public int CurrentIndex { get; private set; }
        public TutorialLesson Current => CurrentIndex < lessons.Length ? lessons[CurrentIndex] : null;
        public IReadOnlyList<TutorialLesson> Lessons => lessons;
        public bool IsFinished => CurrentIndex >= lessons.Length;
        public TutorialCard Card => card;

        public void Configure(TutorialLesson[] levelLessons, TutorialCard tutorialCard, PlayableDirector shot, Cinemachine.CinemachineVirtualCamera camera)
        {
            lessons = levelLessons;
            card = tutorialCard;
            superFartShot = shot;
            shotCamera = camera;
        }

        private void OnEnable()
        {
            for (int i = 0; i < lessons.Length; i++)
            {
                lessons[i].Entered += OnLessonEntered;
                lessons[i].Completed += OnLessonCompleted;
            }
            GameEvents.OnSuperFart += OnSuperFart;
            GameEvents.OnRespawn += OnRespawn;
        }

        private void OnDisable()
        {
            for (int i = 0; i < lessons.Length; i++)
            {
                lessons[i].Entered -= OnLessonEntered;
                lessons[i].Completed -= OnLessonCompleted;
            }
            GameEvents.OnSuperFart -= OnSuperFart;
            GameEvents.OnRespawn -= OnRespawn;
            if (pings != null)
                pings.CountdownTick -= OnCountdown;
        }

        // La balsa la crea RaftSpawner al empezar el nivel; las pruebas pueden atar una balsa propia.
        public void Bind(RaftController levelRaft, IReadOnlyList<PlayerAvatar> crew)
        {
            raft = levelRaft;
            meter = raft.GetComponent<TeamMeter>();
            if (pings != null)
                pings.CountdownTick -= OnCountdown;
            pings = raft.GetComponent<PingSystem>();
            if (pings != null)
                pings.CountdownTick += OnCountdown;
            avatars = crew;
            for (int i = 0; i < lessons.Length; i++)
                lessons[i].Bind(crew, raft);
            if (shotCamera != null)
            {
                shotCamera.Follow = raft.transform;
                shotCamera.LookAt = raft.transform;
            }
            CurrentIndex = 0;
            BeginCurrent(true);
        }

        private void Update()
        {
            if (raft == null)
            {
                var manager = LevelManager.Current;
                if (manager != null && manager.Raft != null)
                    Bind(manager.Raft, manager.Avatars);
                return;
            }
            KeepMeterReady();
            TrackIdle();
        }

        // Sin entrada de ningún humano durante 4 s, el cartel parpadea y la tecla rebota (PV-83).
        private void TrackIdle()
        {
            if (card == null)
                return;
            if (IsFinished)
            {
                if (finalShown >= 0f && Time.time - finalShown > FINAL_CARD_SECONDS)
                {
                    card.Hide();
                    finalShown = -1f;
                }
                return;
            }
            bool input = false;
            int count = avatars != null ? avatars.Count : 0;
            if (lastCommands.Length != count)
                lastCommands = new PlayerCommand[count];
            for (int i = 0; i < count; i++)
            {
                var avatar = avatars[i];
                if (avatar == null || avatar.TryGetComponent<Bots.BotBrain>(out _))
                    continue;
                var command = avatar.Command;
                input |= TutorialGuide.HasInput(command, lastCommands[i]);
                lastCommands[i] = command;
            }
            card.SetIdle(idle.Tick(Time.deltaTime, input || !card.IsShowing || card.IsCelebrating));
        }

        private void BeginCurrent(bool showCard)
        {
            var lesson = Current;
            if (lesson == null)
                return;
            lesson.Begin();
            if (showCard)
                ShowCard(lesson);
        }

        private void ShowCard(TutorialLesson lesson)
        {
            if (card == null)
                return;
            var players = Players;
            CountCrew(players, out int humans, out int bots);
            idle.Reset();
            card.Show(lesson.Step, players, CurrentIndex + 1, TutorialGuide.StepCount(lessons.Length),
                TutorialGuide.HintKey(lesson.Step.condition, humans, bots));
        }

        private static IReadOnlyList<PlayerSlot> Players => Services.IsReady && Services.Session != null ? Services.Session.Players : null;

        private static void CountCrew(IReadOnlyList<PlayerSlot> players, out int humans, out int bots)
        {
            humans = 0;
            bots = 0;
            for (int i = 0; players != null && i < players.Count; i++)
            {
                if (players[i].IsBot)
                    bots++;
                else
                    humans++;
            }
        }

        // Último paso: "Llega a la meta" con la ayuda del equipo.
        private void ShowFinalCard()
        {
            var players = Players;
            CountCrew(players, out int humans, out int bots);
            int count = TutorialGuide.StepCount(lessons.Length);
            card.Show(null, players, count, count, TutorialGuide.CrewHintKey(humans, bots));
            finalShown = Time.time;
        }

        private void OnLessonEntered(TutorialLesson lesson)
        {
            int index = System.Array.IndexOf(lessons, lesson);
            // Una lección saltada por otro camino (p. ej. romper la pared de globos de un golpe) cuenta como cumplida.
            while (index > CurrentIndex && Current != null)
                Current.Complete();
            if (lesson != Current)
                return;
            ShowCard(lesson);
            if (lesson.Step.fillTeamMeter)
                FillMeter();
        }

        private void OnLessonCompleted(TutorialLesson lesson)
        {
            if (lesson != Current)
                return;
            // "¡Bien hecho!" en el cartel; el siguiente paso sale al terminar (TutorialCard lo aplaza).
            if (card != null)
                card.Celebrate();
            if (Services.IsReady)
                Services.Audio.Play(SoundId.Checkpoint, raft != null ? raft.transform.position : transform.position);
            CurrentIndex++;
            // La siguiente empieza ya; su cartel sale al entrar en su zona (o enseguida si la balsa ya está dentro).
            var next = Current;
            BeginCurrent(next != null && next.RaftInZone);
            if (next == null && card != null)
                ShowFinalCard();
        }

        private void OnCountdown(int value)
        {
            var lesson = Current;
            if (lesson != null)
                lesson.OnCountdown(value);
        }

        private void OnRespawn()
        {
            var lesson = Current;
            if (lesson != null)
                lesson.ResetProgress();
        }

        // ---------------------------------------------------------------- lección 10
        private void FillMeter()
        {
            if (meter == null || meter.IsFull || filling != null)
                return;
            filling = StartCoroutine(FillRoutine());
        }

        private IEnumerator FillRoutine()
        {
            float from = meter.Value;
            float t = 0f;
            while (t < meterFillTime)
            {
                t += Time.deltaTime;
                meter.Set(Mathf.Lerp(from, meter.Max, t / meterFillTime));
                yield return null;
            }
            meter.Set(meter.Max);
            filling = null;
        }

        // Si el salto falla y la balsa vuelve al agua dentro de la zona, el medidor se llena otra vez.
        private void KeepMeterReady()
        {
            var lesson = Current;
            if (lesson == null || !lesson.Step.fillTeamMeter || !lesson.RaftInZone || raft.Buoyancy.IsAirborne)
                return;
            if (Time.time - lastSuperFart >= refillDelay)
                FillMeter();
        }

        private void OnSuperFart(float power)
        {
            lastSuperFart = Time.time;
            if (shotPlayed || superFartShot == null)
                return;
            // OnSuperFart llega también a la lección, que puede completarse antes que esto: se mira la lección del muro.
            for (int i = 0; i < lessons.Length; i++)
            {
                if (lessons[i].Step.condition != TutorialCondition.SuperFart)
                    continue;
                if (lessons[i].IsActive || (lessons[i].IsComplete && CurrentIndex == i + 1))
                {
                    shotPlayed = true;
                    superFartShot.time = 0;
                    superFartShot.Play();
                }
                return;
            }
        }
    }
}
