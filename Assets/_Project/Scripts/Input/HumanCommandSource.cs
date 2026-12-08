using UnityEngine;
using UnityEngine.InputSystem;

namespace GasSafari.Input
{
    [RequireComponent(typeof(PlayerInput))]
    public class HumanCommandSource : MonoBehaviour, IPlayerCommandSource
    {
        private const float PING_THRESHOLD = 0.5f;

        private InputAction move, aim, fart, hold, ability, grab, superLeft, superRight, ping, jump;
        private PlayerInput playerInput;
        private byte fartPresses, abilityPresses, jumpPresses;
        // Opción "Pulsar" de Aguantar y Agarrarse: se alterna con cada pulsación.
        private bool holdToggled, grabToggled;

        public PlayerCommand Current
        {
            get
            {
                var moveValue = move.ReadValue<Vector2>();
                // Modo Espejo: lo que el jugador ve a la izquierda es la derecha del mundo.
                return Core.MirrorView.Apply(new PlayerCommand
                {
                    SeatMove = moveValue.x,
                    Aim = Mathf.Clamp(aim.ReadValue<Vector2>().x * Progression.GameSettings.AimFactor, -1f, 1f),
                    FartHeld = fart.IsPressed(),
                    HoldHeld = Progression.GameSettings.ToggleHold ? holdToggled : hold.IsPressed(),
                    AbilityHeld = ability.IsPressed(),
                    GrabHeld = Progression.GameSettings.ToggleHold ? grabToggled : grab.IsPressed(),
                    SuperHeld = superLeft.IsPressed() && superRight.IsPressed(),
                    FartPresses = fartPresses,
                    AbilityPresses = abilityPresses,
                    JumpPresses = jumpPresses,
                    Ping = ToPing(ping.ReadValue<Vector2>()),
                    Swim = moveValue,
                    DriveWithMove = playerInput.currentControlScheme == "Keyboard"
                });
            }
        }

        private void Awake()
        {
            playerInput = GetComponent<PlayerInput>();
            var map = playerInput.actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            aim = map.FindAction("Aim", true);
            fart = map.FindAction("Fart", true);
            hold = map.FindAction("Hold", true);
            ability = map.FindAction("Ability", true);
            grab = map.FindAction("Grab", true);
            superLeft = map.FindAction("SuperLeft", true);
            superRight = map.FindAction("SuperRight", true);
            ping = map.FindAction("Ping", true);
            jump = map.FindAction("Jump", true);
        }

        private void OnEnable()
        {
            fart.performed += CountFart;
            hold.performed += ToggleHoldAction;
            grab.performed += ToggleGrabAction;
            ability.performed += CountAbility;
            jump.performed += CountJump;
        }

        private void OnDisable()
        {
            fart.performed -= CountFart;
            hold.performed -= ToggleHoldAction;
            grab.performed -= ToggleGrabAction;
            ability.performed -= CountAbility;
            jump.performed -= CountJump;
        }

        // No usar nombres On<Acción>: PlayerInput en modo SendMessages los llamaría con otra firma.
        private void CountFart(InputAction.CallbackContext context) => fartPresses++;
        private void ToggleHoldAction(InputAction.CallbackContext context) => holdToggled = !holdToggled;
        private void ToggleGrabAction(InputAction.CallbackContext context) => grabToggled = !grabToggled;
        private void CountAbility(InputAction.CallbackContext context) => abilityPresses++;
        private void CountJump(InputAction.CallbackContext context) => jumpPresses++;

        private static PingType ToPing(Vector2 value)
        {
            if (value.y > PING_THRESHOLD) return PingType.Now;
            if (value.y < -PING_THRESHOLD) return PingType.Wait;
            if (value.x < -PING_THRESHOLD) return PingType.TurnLeft;
            if (value.x > PING_THRESHOLD) return PingType.TurnRight;
            return PingType.None;
        }
    }
}
