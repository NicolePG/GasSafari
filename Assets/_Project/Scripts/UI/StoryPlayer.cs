using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.EventSystems;
using UnityEngine.Playables;

namespace GasSafari.UI
{
    // Reproduce una viñeta de historia con Timeline (docs/01): una pista de activación por imagen, una tras otra. Corre en tiempo
    // sin escalar. Cualquier botón la salta (tras una pausa corta para no saltarse sola con el botón que la abrió).
    public class StoryPlayer : MonoBehaviour
    {
        public const float SKIP_GRACE = 0.4f;
        private const float FADE_IN = 0.5f;

        [SerializeField] private PlayableDirector director;
        [SerializeField] private CanvasGroup[] panels;
        [SerializeField] private TMP_Text[] captions;
        [SerializeField] private GameObject skipHint;

        private float startedAt;
        private bool finished;
        private bool raceIntro;
        private double manualSpeed;
        private BaseInputModule blockedInput;

        public bool IsPlaying { get; private set; }
        public bool Skipped { get; private set; }
        public PlayableDirector Director => director;
        // Imagen que se ve ahora (-1 si ninguna).
        public int PanelIndex { get; private set; } = -1;
        public int PanelCount => panels == null ? 0 : panels.Length;

        public event Action Finished;

        // Abre la viñeta: instancia su lienzo, pone los pies de texto y la reproduce. 'onFinished' se llama al terminar o saltar.
        public static StoryPlayer Play(StoryVignetteData data, Action onFinished = null, bool modal = false,
            bool raceIntro = false, float durationLimit = 0f)
        {
            if (data == null || data.prefab == null)
            {
                onFinished?.Invoke();
                return null;
            }
            var go = Instantiate(data.prefab);
            go.name = data.prefab.name;
            var player = go.GetComponent<StoryPlayer>();
            player.raceIntro = raceIntro;
            if (modal && EventSystem.current != null)
            {
                player.blockedInput = EventSystem.current.GetComponent<BaseInputModule>();
                if (player.blockedInput != null && player.blockedInput.enabled)
                    player.blockedInput.enabled = false;
                else
                    player.blockedInput = null;
            }
            if (onFinished != null)
                player.Finished += onFinished;
            player.Begin(data, durationLimit);
            return player;
        }

        private void Begin(StoryVignetteData data, float durationLimit)
        {
            for (int i = 0; captions != null && i < captions.Length; i++)
            {
                string text = data.CaptionFor(i);
                if (!string.IsNullOrEmpty(text))
                    LocalizedText.Bind(captions[i], data.panels[i].captionKey);
                // Sin texto, la franja del pie no se dibuja.
                captions[i].transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(text));
            }
            if (skipHint != null && skipHint.TryGetComponent<TMP_Text>(out var hintLabel))
                LocalizedText.Bind(hintLabel, raceIntro ? "story.race_skip" : "story.skip");
            startedAt = Time.unscaledTime;
            IsPlaying = true;
            director.stopped += OnStopped;
            if (durationLimit > 0f && director.duration > durationLimit)
                manualSpeed = director.duration / durationLimit;
            director.timeUpdateMode = manualSpeed > 0 ? DirectorUpdateMode.Manual : DirectorUpdateMode.UnscaledGameTime;
            director.Play();
        }

        private void OnStopped(PlayableDirector _)
        {
            Finish();
        }

        public void Skip()
        {
            if (finished)
                return;
            Skipped = true;
            director.Stop();
            Finish();
        }

        private void Finish()
        {
            if (finished)
                return;
            finished = true;
            IsPlaying = false;
            if (blockedInput != null)
                StartCoroutine(FinishModal());
            else
                Complete();
        }

        private IEnumerator FinishModal()
        {
            // El botón que salta la viñeta no debe activar también la pantalla que queda debajo.
            yield return null;
            RestoreInput();
            Complete();
        }

        private void Complete()
        {
            Finished?.Invoke();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (director != null)
                director.stopped -= OnStopped;
            RestoreInput();
        }

        private void RestoreInput()
        {
            if (blockedInput != null)
                blockedInput.enabled = true;
            blockedInput = null;
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            if (manualSpeed > 0)
            {
                double next = director.time + Time.unscaledDeltaTime * manualSpeed;
                if (next >= director.duration)
                {
                    director.Stop();
                    Finish();
                    return;
                }
                director.time = next;
                director.Evaluate();
            }

            PanelIndex = -1;
            for (int i = 0; panels != null && i < panels.Length; i++)
            {
                if (!panels[i].gameObject.activeInHierarchy)
                    continue;
                PanelIndex = i;
                // Aparece con un fundido de entrada.
                panels[i].alpha = Mathf.MoveTowards(panels[i].alpha, 1f, Time.unscaledDeltaTime / FADE_IN);
            }

            if (Time.unscaledTime - startedAt >= SKIP_GRACE && (raceIntro ? RaceSkipPressed() : AnyButtonPressed()))
                Skip();
        }

        private static bool RaceSkipPressed()
        {
            if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame ||
                Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                return true;
            foreach (var pad in Gamepad.all)
                if (pad.buttonSouth.wasPressedThisFrame)
                    return true;
            return false;
        }

        private static bool AnyButtonPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                return true;
            foreach (var pad in Gamepad.all)
            {
                foreach (var control in pad.allControls)
                {
                    if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame)
                        return true;
                }
            }
            var mouse = Mouse.current;
            return mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame
                || mouse.middleButton.wasPressedThisFrame || mouse.forwardButton.wasPressedThisFrame || mouse.backButton.wasPressedThisFrame);
        }
    }
}
