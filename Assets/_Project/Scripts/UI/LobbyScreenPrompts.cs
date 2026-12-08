using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace GasSafari.UI
{
    public partial class LobbyScreen
    {
        private static string SeatStatusKey(LobbySelection.Seat seat)
        {
            switch (seat)
            {
                case LobbySelection.Seat.Bot: return "select.bot";
                case LobbySelection.Seat.Partner: return "select.dual_partner";
                case LobbySelection.Seat.Ready: return "select.confirmed";
                default: return "select.choosing";
            }
        }

        private void RefreshPrompts()
        {
            var leader = FirstHuman();
            var kind = InputGlyphs.KindOf(leader?.Slot.Input);
            string joinKey = JoinControlKey();
            string fallbackJoinKey = kind == InputDeviceKind.Keyboard ? "input.space" : ConfirmControlKey(kind);
            string joinControl = Localized(joinKey ?? fallbackJoinKey);
            joinStep.SetKey("select.step.join", joinControl);
            chooseStep.SetKey(kind == InputDeviceKind.Keyboard ? "select.step.choose_keyboard" :
                "select.step.choose_gamepad", Localized(ConfirmControlKey(kind)));
            startStep.SetKey(kind == InputDeviceKind.PlayStation ? "select.step.start_options" :
                kind == InputDeviceKind.Xbox ? "select.step.start_gamepad" : "select.step.start");

            foreach (var column in columns)
            {
                if (!column.IsOccupied)
                {
                    column.Join.SetKey(joinKey != null ? "select.join.prompt" : "select.join.connect", joinControl);
                }
            }

            if (IsStarting)
            {
                status.SetKey("select.starting");
                return;
            }

            switch (readiness)
            {
                case LobbySelection.Readiness.Ready: status.SetKey("select.status.ready"); break;
                case LobbySelection.Readiness.WaitingForOthers: status.SetKey("select.status.waiting"); break;
                case LobbySelection.Readiness.Choosing: status.SetKey("select.status.choose"); break;
                default: status.SetKey(joinKey != null ? "select.status.join" : "select.join.connect", joinControl); break;
            }
        }

        private static string ConfirmControlKey(InputDeviceKind device) =>
            device == InputDeviceKind.PlayStation ? "input.cross" : device == InputDeviceKind.Xbox ? "input.a" : "input.enter";

        private static string JoinControlKey()
        {
            bool keyboard = false;
            bool xbox = false;
            bool playStation = false;
            foreach (var device in InputSystem.devices)
            {
                if (!device.enabled || PlayerInput.FindFirstPairedToDevice(device) != null)
                    continue;
                if (device is DualShockGamepad) playStation = true;
                else if (device is Gamepad) xbox = true;
                else if (device is Keyboard) keyboard = true;
            }
            if (keyboard)
                return xbox || playStation ? "input.join_both" : "input.space";
            if (xbox)
                return playStation ? "input.a_cross" : "input.a";
            return playStation ? "input.cross" : null;
        }
    }
}
