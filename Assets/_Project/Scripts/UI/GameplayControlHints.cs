using System.Collections.Generic;
using System.Text;
using GasSafari.Abilities;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Save;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GasSafari.UI
{
    public sealed class GameplayControlHints : MonoBehaviour
    {
        private const float LegendSeconds = 6f;
        private const float TipSeconds = 10f;
        private const float CoopSeconds = 6f;
        private const float ReminderInterval = 30f;
        private const float CrocodileSeconds = 7f;
        private const float BossSeconds = 7f;
        private const float MangoSeconds = 4f;
        private static bool warnedAboutCrocodiles;
        private static bool explainedForward;
        private static readonly string[] Reminders =
        {
            "gameplay.tip.steer", "gameplay.tip.W1-2", "gameplay.tip.skill"
        };

        private readonly List<AbilityRunner> runners = new List<AbilityRunner>();
        private readonly StringBuilder names = new StringBuilder();
        private LevelManager level;
        private PauseController pause;
        private GameObject box;
        private LocalizedText controls;
        private LocalizedText abilities;
        private string tip;
        private float remaining;
        private float reminderIn = ReminderInterval;
        private int reminderIndex;
        private int cooling;
        private bool showTip;
        private bool started;
        private bool introTipChecked;
        private bool coopTipChecked;
        private bool wasShowingBeforeCrocodiles;
        private bool showForwardBoost;
        private float crocodileHintRemaining;
        // Aviso de encuentro (cocodrilos, pulpo, dragón): clave, acción cuya tecla real se muestra y el aviso siguiente.
        private string specialKey;
        private string specialAction;
        private string nextKey;
        private string nextAction;
        private float nextSeconds;
        private Hazards.StoryBossEncounter boss;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetSession()
        {
            warnedAboutCrocodiles = false;
            explainedForward = false;
        }

        public void Bind(LevelManager manager)
        {
            level = manager;
            pause = FindFirstObjectByType<PauseController>();
            level.StateChanged += OnState;
            if (level.Crocodiles != null)
                level.Crocodiles.Appeared += OnCrocodiles;
            boss = level.StoryBoss;
            if (boss != null)
            {
                boss.Appeared += OnStoryBoss;
                boss.MangosAppeared += OnMangos;
            }
            Localization.Changed += Refresh;
            OnState(level.State);
        }

        private void OnDestroy()
        {
            if (level != null)
            {
                level.StateChanged -= OnState;
                if (level.Crocodiles != null)
                    level.Crocodiles.Appeared -= OnCrocodiles;
            }
            if (boss != null)
            {
                boss.Appeared -= OnStoryBoss;
                boss.MangosAppeared -= OnMangos;
            }
            Localization.Changed -= Refresh;
        }

        public static string FirstTip(SaveData.SettingsRecord settings, string levelId, System.Func<bool> save)
        {
            int bit;
            switch (levelId)
            {
                case "W1-1": bit = 1; break;
                case "W1-2": bit = 2; break;
                case "W1-3": bit = 4; break;
                default: return null;
            }
            if (!settings.tips || (settings.seenLevelControlTips & bit) != 0)
                return null;

            settings.seenLevelControlTips |= bit;
            if (!save())
                settings.seenLevelControlTips &= ~bit;
            return "gameplay.tip." + levelId;
        }

        private void OnState(LevelState state)
        {
            if (state == LevelState.Finished || state == LevelState.Results)
            {
                if (box != null)
                    box.SetActive(false);
                return;
            }
            if (started || state != LevelState.Running || !Services.IsReady || FirstLocal() == null)
                return;

            started = true;
            foreach (var slot in Services.Session.Players)
            {
                if ((slot.Input != null || !slot.IsBot && !slot.IsRemote) && FindAvatar(slot) is PlayerAvatar avatar &&
                    avatar.TryGetComponent(out AbilityRunner runner))
                    runners.Add(runner);
                else
                    runners.Add(null);
            }
            Build();
            remaining = LegendSeconds;
            if (!explainedForward && InputGlyphs.KindOf(FirstLocal().Input) == InputDeviceKind.Keyboard)
                showForwardBoost = explainedForward = true;
            Refresh();
        }

        private PlayerAvatar FindAvatar(PlayerSlot slot)
        {
            foreach (var avatar in level.Avatars)
                if (avatar != null && avatar.Character == slot.Character && avatar.PlayerColor == slot.Color)
                    return avatar;
            return null;
        }

        private void Build()
        {
            var panel = UiFactory.Picture(transform, "GameplayControls", (Sprite)null, new Color(0.06f, 0.1f, 0.15f, 0.91f), false);
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(1010f, 86f), new Vector2(0f, 35f));
            box = panel.gameObject;
            controls = UiFactory.Label(panel.transform, "Controls", null, 25f, color: UiFactory.Cream);
            abilities = UiFactory.Label(panel.transform, "Abilities", null, 24f, color: UiFactory.Gold);
            UiFactory.Region(controls.Label.rectTransform, new Vector2(0f, 0.50f), Vector2.one, new Vector4(14f, 14f, 2f, 2f));
            UiFactory.Region(abilities.Label.rectTransform, Vector2.zero, new Vector2(1f, 0.50f), new Vector4(14f, 14f, 2f, 2f));
        }

        private void Update()
        {
            if (box == null || level.State != LevelState.Running || level.IsPaused ||
                (pause != null && pause.IsOpen) || OptionsOverlay.IsOpen)
                return;
            if (crocodileHintRemaining > 0f)
            {
                crocodileHintRemaining = Mathf.Max(0f, crocodileHintRemaining - Time.unscaledDeltaTime);
                if (crocodileHintRemaining <= 0f)
                {
                    if (nextKey != null)
                    {
                        specialKey = nextKey;
                        specialAction = nextAction;
                        nextKey = nextAction = null;
                        crocodileHintRemaining = nextSeconds > 0f ? nextSeconds : BossSeconds;
                        nextSeconds = 0f;
                    }
                    else
                        box.SetActive(wasShowingBeforeCrocodiles);
                    Refresh();
                }
                return;
            }
            bool tipsEnabled = Services.Progression.Data.settings.tips;
            if (introTipChecked && tipsEnabled)
                reminderIn -= Time.unscaledDeltaTime;
            if (!box.activeSelf)
            {
                if (tipsEnabled && reminderIn <= 0f)
                {
                    ShowTip(Reminders[reminderIndex]);
                    reminderIndex = (reminderIndex + 1) % Reminders.Length;
                    reminderIn = ReminderInterval;
                }
                return;
            }
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0f)
            {
                showForwardBoost = false;
                if (!coopTipChecked)
                {
                    coopTipChecked = true;
                    string coop = tipsEnabled ? CoopTipKey(Services.Session.Players, level.IsReplica) : null;
                    if (coop != null)
                    {
                        ShowTip(coop, CoopSeconds, false);
                        return;
                    }
                }
                if (!introTipChecked && !level.IsReplica && Services.Session.RunMode == Progression.ProgressionRules.MODE_STORY)
                {
                    var progress = Services.Progression;
                    string first = FirstTip(progress.Data.settings, level.Data?.id, progress.Save);
                    if (first != null)
                    {
                        ShowTip(first);
                        return;
                    }
                }
                introTipChecked = true;
                box.SetActive(false);
                return;
            }
            int mask = CoolingMask();
            if (mask != cooling)
                Refresh();
        }

        private void OnCrocodiles()
        {
            if (box == null || warnedAboutCrocodiles)
                return;
            warnedAboutCrocodiles = true;
            ShowSpecial("gameplay.tip.crocodiles", "Fart", CrocodileSeconds);
        }

        // PV-86: cada vez que sale un jefe, 7 s con la tecla real: el pulpo explica los mangos (habilidad) y el choque; el
        // dragón, los pedos (tecla de pedo), el SYNC y el choque. La barra del jefe deja un recordatorio fijo.
        private void OnStoryBoss()
        {
            if (box == null || boss == null)
                return;
            bool octopus = boss.State.Kind == StoryBossKind.Octopus;
            ShowSpecial(octopus ? "gameplay.tip.octopus" : "gameplay.tip.dragon", octopus ? "Ability" : "Fart", BossSeconds);
            if (octopus && boss.HasMangosNow)
                QueueMangos();
        }

        // Pista corta de los mangos de munición (después del aviso del jefe si aún se está mostrando).
        private void OnMangos()
        {
            if (box == null || boss == null || boss.State.Kind != StoryBossKind.Octopus)
                return;
            if (crocodileHintRemaining > 0f)
                QueueMangos();
            else
                ShowSpecial("gameplay.tip.boss_mangos", "Ability", MangoSeconds);
        }

        private void QueueMangos()
        {
            if (specialKey == "gameplay.tip.boss_mangos" || nextKey == "gameplay.tip.boss_mangos")
                return;
            nextKey = "gameplay.tip.boss_mangos";
            nextAction = "Ability";
            nextSeconds = MangoSeconds;
        }

        // Teclas reales de una acción para todos los jugadores locales ("Y · E").
        internal static string LocalBindings(string action)
        {
            var text = new StringBuilder();
            if (!Services.IsReady)
                return "";
            foreach (var player in Services.Session.Players)
            {
                if (player.Input == null)
                    continue;
                if (text.Length > 0)
                    text.Append(" · ");
                text.Append(Binding(player, action));
            }
            return text.ToString();
        }

        private void ShowSpecial(string key, string action, float seconds)
        {
            if (crocodileHintRemaining <= 0f)
                wasShowingBeforeCrocodiles = box.activeSelf;
            specialKey = key;
            specialAction = action;
            nextKey = nextAction = null;
            nextSeconds = 0f;
            crocodileHintRemaining = seconds;
            box.SetActive(true);
            Refresh();
        }

        private void ShowTip(string key) => ShowTip(key, TipSeconds, true);

        private void ShowTip(string key, float seconds, bool introChecked)
        {
            introTipChecked |= introChecked;
            showTip = true;
            tip = key;
            remaining = seconds;
            box.SetActive(true);
            Refresh();
        }

        private int CoolingMask()
        {
            int mask = 0;
            for (int i = 0; i < runners.Count; i++)
                if (runners[i] != null && !runners[i].Cooldown.IsReady)
                    mask |= 1 << i;
            return mask;
        }

        private void Refresh()
        {
            var slot = FirstLocal();
            if (box == null || slot == null)
                return;
            cooling = CoolingMask();
            var table = LocalizedText.Table;
            if (crocodileHintRemaining > 0f)
            {
                names.Clear();
                foreach (var player in Services.Session.Players)
                {
                    if (player.Input == null || specialAction == null)
                        continue;
                    if (names.Length > 0)
                        names.Append(" · ");
                    names.Append(Binding(player, specialAction));
                }
                controls.SetLiteral(table.Format(specialKey ?? "gameplay.tip.crocodiles", names.ToString()));
                abilities.SetLiteral("");
                return;
            }
            controls.SetLiteral(showTip
                ? table.Format(tip == "gameplay.tip.steer" && InputGlyphs.KindOf(slot.Input) == InputDeviceKind.Keyboard
                    ? "gameplay.tip.steer.keyboard" : tip, Move(slot), Push(slot), Super(slot))
                : Legend(slot));
            names.Clear();
            if (showForwardBoost)
                names.Append(table.Get("gameplay.tip.forward_boost"));
            AppendAbilities(names, runners, cooling);
            abilities.SetLiteral(names.ToString());
        }

        internal static PlayerSlot FirstLocal()
        {
            if (!Services.IsReady)
                return null;
            foreach (var slot in Services.Session.Players)
                if (slot.Input != null)
                    return slot;
            return null;
        }

        // PV-83: aviso breve al empezar cuando hay más de un humano (local) o la carrera es online.
        public static string CoopTipKey(IReadOnlyList<PlayerSlot> players, bool replica)
        {
            int humans = 0;
            bool remote = replica;
            foreach (var slot in players)
            {
                remote |= slot.IsRemote;
                if (!slot.IsBot)
                    humans++;
            }
            if (remote)
                return "gameplay.tip.online";
            return humans >= 2 ? "gameplay.tip.coop" : null;
        }

        internal static string Legend(PlayerSlot slot) => LocalizedText.Table.Format("gameplay.controls",
            Move(slot), Push(slot), Super(slot), Binding(slot, "Pause"));

        // PV-83: en teclado lo que hace avanzar la balsa es ↑/W (empuje hacia la proa); Espacio empuja desde el asiento.
        internal static string Push(PlayerSlot slot)
        {
            string fart = Binding(slot, "Fart");
            if (slot.Partner != null || InputGlyphs.KindOf(slot.Input) != InputDeviceKind.Keyboard)
                return fart;
            return LocalizedText.Table.Format("gameplay.push.keyboard", fart);
        }

        internal static void AppendAbilities(StringBuilder target, IReadOnlyList<AbilityRunner> abilityRunners = null, int mask = 0)
        {
            var table = LocalizedText.Table;
            var players = Services.Session.Players;
            for (int i = 0; i < players.Count; i++)
            {
                var slot = players[i];
                var owner = AbilityOwner(slot);
                if (owner == null || slot.Character?.ability == null)
                    continue;
                var kind = InputGlyphs.KindOf(owner.Input);
                string button = owner != slot || slot.Partner == null ? Binding(owner, "Ability") :
                    table.Get(kind == InputDeviceKind.PlayStation ? "gameplay.dual.ps" : "gameplay.dual.xbox");
                if (target.Length > 0)
                    target.Append("  ·  ");
                target.Append(table.Format("gameplay.ability", slot.Index + 1, button,
                    table.Get(slot.Character.KeyBase + ".ability_name")));
                if (abilityRunners != null && i < abilityRunners.Count && abilityRunners[i] != null && (mask & (1 << i)) != 0)
                    target.Append(table.Get("gameplay.cooling"));
            }
        }

        private static PlayerSlot AbilityOwner(PlayerSlot slot)
        {
            if (slot.Input != null)
                return slot;
            if (!slot.IsBot && !slot.IsRemote)
                foreach (var candidate in Services.Session.Players)
                    if (candidate.Partner == slot)
                        return candidate;
            return null;
        }

        private static string Move(PlayerSlot slot)
        {
            var kind = InputGlyphs.KindOf(slot.Input);
            var table = LocalizedText.Table;
            if (slot.Partner != null)
                return table.Get("gameplay.move.dual");
            if (kind != InputDeviceKind.Keyboard)
                return table.Get("gameplay.move.pad");
            var move = slot.Input.actions.FindAction("Player/Move", true);
            bool remapped = false;
            foreach (var binding in move.bindings)
                remapped |= binding.isPartOfComposite && binding.overridePath != null;
            if (!remapped)
                return table.Get("gameplay.move.keyboard");

            var keys = new StringBuilder();
            for (int i = 0; i < move.bindings.Count; i++)
            {
                if (!move.bindings[i].isPartOfComposite || string.IsNullOrEmpty(move.bindings[i].effectivePath))
                    continue;
                if (keys.Length > 0)
                    keys.Append('/');
                keys.Append(move.GetBindingDisplayString(i));
            }
            return keys.ToString();
        }

        private static string Super(PlayerSlot slot)
        {
            if (slot.Partner != null)
                return LocalizedText.Table.Get(InputGlyphs.KindOf(slot.Input) == InputDeviceKind.PlayStation ? "input.cross" : "input.a");
            string left = Binding(slot, "SuperLeft");
            string right = Binding(slot, "SuperRight");
            return left == right ? left : left + " + " + right;
        }

        private static string Binding(PlayerSlot slot, string name)
        {
            var action = slot.Input.actions.FindAction("Player/" + name, true);
            string group = InputGlyphs.KindOf(slot.Input) == InputDeviceKind.Keyboard ? "Keyboard" : "Gamepad";
            int index = action.GetBindingIndex(InputBinding.MaskByGroup(group));
            if (index < 0)
                return "—";
            string path = action.bindings[index].effectivePath;
            var table = LocalizedText.Table;
            if (path == "<Keyboard>/space")
                return table.Get("input.space");
            if (path == "<Keyboard>/escape")
                return "Esc";
            if (path == "<Keyboard>/f")
                return "F";
            if (path == "<Keyboard>/r")
                return "R";
            if (InputGlyphs.KindOf(slot.Input) == InputDeviceKind.PlayStation)
            {
                switch (path)
                {
                    case "<Gamepad>/rightTrigger": return slot.Partner == null ? "R2" : "L2 / R2";
                    case "<Gamepad>/leftShoulder": return "L1";
                    case "<Gamepad>/rightShoulder": return "R1";
                    case "<Gamepad>/start": return "Options";
                    case "<Gamepad>/buttonNorth": return table.Get("gameplay.triangle");
                }
            }
            switch (path)
            {
                case "<Gamepad>/rightTrigger": return slot.Partner == null ? "RT" : "LT / RT";
                case "<Gamepad>/leftShoulder": return "LB";
                case "<Gamepad>/rightShoulder": return "RB";
                case "<Gamepad>/start": return "Start";
                case "<Gamepad>/buttonNorth": return "Y";
            }
            return action.GetBindingDisplayString(index);
        }
    }
}
