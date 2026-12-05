using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Cinemachine;
using GasSafari.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GasSafari.UI
{
    public sealed class PhotoMode : MonoBehaviour
    {
        // Decisión provisional, pendiente de playtest.
        public const float TravelRadius = 24f;
        private const float MoveSpeed = 8f;
        private const float TurnSpeed = 95f;
        private const float PitchLimit = 85f;

        private readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        private Camera cameraView;
        private CinemachineBrain brain;
        private bool brainWasEnabled;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private float yaw, pitch;
        private Keyboard keyboard;
        private Gamepad pad;
        private Canvas overlay;
        private LocalizedText filterLabel, statusLabel;
        private PhotoFilters filters;
        private Coroutine capture;

        public bool IsActive { get; private set; }
        public string LastCapturePath { get; private set; }
        public event Action ReturnedToPause;

        public bool Begin(Camera view, PlayerSlot owner)
        {
            if (IsActive || view == null || !Services.TimeController.IsPaused || Services.Session.IsOnline)
                return false;

            cameraView = view;
            var cameraTransform = view.transform;
            startPosition = cameraTransform.position;
            startRotation = cameraTransform.rotation;
            yaw = startRotation.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0f, startRotation.eulerAngles.x);
            brain = view.GetComponent<CinemachineBrain>();
            brainWasEnabled = brain != null && brain.enabled;
            if (brainWasEnabled)
                brain.enabled = false;

            keyboard = owner?.Input == null ? Keyboard.current : null;
            pad = null;
            if (owner?.Input != null)
                foreach (var device in owner.Input.devices)
                {
                    keyboard ??= device as Keyboard;
                    pad ??= device as Gamepad;
                }

            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.enabled)
                    continue;
                hiddenCanvases.Add(canvas);
                canvas.enabled = false;
            }

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            filters = new PhotoFilters(view, transform);
            BuildOverlay();
            IsActive = true;
            return true;
        }

        private void BuildOverlay()
        {
            overlay = UiFactory.CreateCanvas("PhotoOverlay", 70);
            var bar = UiFactory.Panel(overlay.transform, "Help", "Panel_Dark");
            UiFactory.Place(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(1540f, 145f), new Vector2(0f, 28f));
            var instructions = UiFactory.Label(bar.transform, "Instructions", "photo.controls", 27f, TextAlignmentOptions.Center, Color.white);
            UiFactory.Place(instructions.Label.rectTransform, new Vector2(0.5f, 1f), new Vector2(1480f, 68f), new Vector2(0f, -8f));
            filterLabel = UiFactory.Label(bar.transform, "Filter", filters.Key, 30f, TextAlignmentOptions.Center, UiFactory.Cream);
            UiFactory.Place(filterLabel.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(410f, 48f), new Vector2(-460f, 8f));
            statusLabel = UiFactory.Label(bar.transform, "Status", null, 30f, TextAlignmentOptions.Center, Color.white);
            UiFactory.Place(statusLabel.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(850f, 48f), new Vector2(175f, 8f));
        }

        private void Update()
        {
            if (!IsActive || cameraView == null)
                return;
            if (keyboard?.backspaceKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            {
                End();
                ReturnedToPause?.Invoke();
                return;
            }

            Vector2 move = pad?.leftStick.ReadValue() ?? Vector2.zero;
            Vector2 look = pad?.rightStick.ReadValue() ?? Vector2.zero;
            float rise = pad == null ? 0f : pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            if (keyboard != null)
            {
                move += new Vector2(Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed), Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed));
                look += new Vector2(Axis(keyboard.rightArrowKey.isPressed, keyboard.leftArrowKey.isPressed), Axis(keyboard.upArrowKey.isPressed, keyboard.downArrowKey.isPressed));
                rise += Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed);
            }
            Move(new Vector3(move.x, rise, move.y), look, Time.unscaledDeltaTime);

            if (keyboard?.fKey.wasPressedThisFrame == true || pad?.buttonNorth.wasPressedThisFrame == true)
            {
                filters.Next();
                filterLabel.SetKey(filters.Key);
            }
            if (keyboard?.enterKey.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true)
                RequestCapture();
        }

        public void RequestCapture()
        {
            if (IsActive && capture == null)
            {
                LastCapturePath = null;
                capture = StartCoroutine(SavePhoto());
            }
        }

        private static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        private void Move(Vector3 movement, Vector2 look, float delta)
        {
            look = Vector2.ClampMagnitude(look, 1f) * (TurnSpeed * delta);
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -PitchLimit, PitchLimit);
            var heading = Quaternion.Euler(0f, yaw, 0f);
            var position = cameraView.transform.position;
            var offset = position - startPosition + heading * Vector3.ClampMagnitude(movement, 1f) * (MoveSpeed * delta);
            Vector3 target = startPosition + Vector3.ClampMagnitude(offset, TravelRadius);
            Vector3 step = target - position;
            if (step.sqrMagnitude > 0f && Physics.SphereCast(position, 0.2f, step.normalized, out var hit, step.magnitude,
                    1 << GameLayers.Environment, QueryTriggerInteraction.Ignore))
                target = position + step.normalized * Mathf.Max(0f, hit.distance - 0.02f);
            cameraView.transform.SetPositionAndRotation(target, Quaternion.Euler(pitch, yaw, 0f));
        }

        private IEnumerator SavePhoto()
        {
            overlay.enabled = false;
            yield return new WaitForEndOfFrame();
            Texture2D frame = null;
            try
            {
                string directory = Path.Combine(Application.persistentDataPath, "Photos");
                Directory.CreateDirectory(directory);
                string name = $"GasSafari-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.png";
                frame = ScreenCapture.CaptureScreenshotAsTexture();
                string path = Path.Combine(directory, name);
                File.WriteAllBytes(path, frame.EncodeToPNG());
                LastCapturePath = path;
                statusLabel.SetKey("photo.saved");
            }
            catch (IOException) { statusLabel.SetKey("photo.failed"); }
            catch (UnauthorizedAccessException) { statusLabel.SetKey("photo.failed"); }
            finally
            {
                if (frame != null)
                    Destroy(frame);
                overlay.enabled = true;
                capture = null;
            }
        }

        public void End()
        {
            if (!IsActive)
                return;
            IsActive = false;
            if (capture != null)
                StopCoroutine(capture);
            capture = null;
            filters.Restore();
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);

            if (cameraView != null)
                cameraView.transform.SetPositionAndRotation(startPosition, startRotation);
            if (brain != null)
                brain.enabled = brainWasEnabled;
            foreach (var canvas in hiddenCanvases)
                if (canvas != null)
                    canvas.enabled = true;
            hiddenCanvases.Clear();
        }

        private void OnDisable() => End();
    }
}
