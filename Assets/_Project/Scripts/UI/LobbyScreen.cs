using System.Collections.Generic;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GasSafari.UI
{
    // Selección de personajes (docs/07 §2, docs/03 Reglas de selección): hasta 4 columnas, "Pulsa A para unirte", carrusel con la
    // pose de selección, stats en barras, sombrero y color de gas, "Listo", y la barra del anfitrión (J1) con Aleatorio, bots y
    // dificultad. Cada jugador maneja su columna con su propio mando o con el teclado; el ratón también funciona.
    public partial class LobbyScreen : MenuScreen
    {
        public const int COLUMNS = 4;
        private const int ROW_CHARACTER = 0;
        private const int ROW_HAT = 1;
        private const int ROW_GAS = 2;
        private const int ROW_DUAL = 3;
        private const int ROW_BAR = 4;
        private const float ARM_TIME = 0.35f;
        private const float START_DELAY = 0.9f;
        private const int START_BUTTON_INDEX = 6;
        private const float STICK = 0.6f;
        private const float REPEAT_DELAY = 0.4f;
        private const float REPEAT_RATE = 0.15f;

        private static readonly string[] StatKeys = { "stat.gas", "stat.puff", "stat.blast", "stat.recharge", "stat.weight" };

        public class Column
        {
            public int Index;
            public GameObject Root;
            public GameObject Empty;
            public GameObject Filled;
            public LocalizedText Join;
            public LocalizedText SeatStatus;
            public InputAction Navigate, Submit, Cancel;
            public Gamepad Pad;
            public Image Ring;
            public Image Badge;
            public Image Pose;
            public LocalizedText Tag;
            public LocalizedText Name;
            public LocalizedText Role;
            public LocalizedText Ability;
            public LocalizedText Difficulty;
            public Image[] Bars = new Image[5];
            public Image HatIcon;
            public LocalizedText HatValue;
            public Image GasIcon;
            public LocalizedText GasValue;
            public Image[] RowHighlight = new Image[4];
            public Button DualButton;
            public LocalizedText DualLabel;
            public Button ReadyButton;
            public LocalizedText ReadyLabel;

            public GameObject TakenNote;

            public PlayerSlot Slot;
            public CharacterData Character;
            public bool Ready;
            public int Row;
            public int RowBeforeReady;
            public float Arm;
            public int HeldX, HeldY;
            public float Repeat;
            public bool IsBot => Slot != null && Slot.IsBot;
            public bool IsOccupied => Slot != null;
        }

        private readonly Column[] columns = new Column[COLUMNS];
        private readonly LobbySelection.Seat[] seats = new LobbySelection.Seat[COLUMNS];
        private LobbySelection.Readiness readiness;
        private Button random;
        private Button addBot;
        private Button removeBot;
        private Button difficultyButton;
        private LocalizedText difficultyLabel;
        private Button back;
        private LocalizedText status;
        private LocalizedText joinStep;
        private LocalizedText chooseStep;
        private LocalizedText startStep;
        private Button start;
        private Button solo;
        private Button[] bar;
        private int barIndex;
        private float startTimer = -1f;
        private bool proceeding;
        private bool subscribed;
        private float[] statMax = new float[5];

        public override bool HandlesOwnNavigation => true;
        public IReadOnlyList<Column> Columns => columns;
        public Button AddBotButton => addBot;
        public Button RemoveBotButton => removeBot;
        public Button DifficultyButton => difficultyButton;
        public Button RandomButton => random;
        public Button BackButton => back;
        public Button StartButton => start;
        public Button SoloButton => solo;
        public bool IsStarting => startTimer >= 0f;
        public bool CanStart => !proceeding && !IsStarting && readiness == LobbySelection.Readiness.Ready;
        public int BotCount
        {
            get
            {
                int count = 0;
                foreach (var column in columns)
                    count += column.IsBot ? 1 : 0;
                return count;
            }
        }

        public int HumanCount
        {
            get
            {
                int count = 0;
                foreach (var column in columns)
                    count += column.IsOccupied && !column.IsBot ? 1 : 0;
                return count;
            }
        }

        // ---------------------------------------------------------------- construcción
        protected override void Build()
        {
            var title = UiFactory.Label(Root, "Title", "select.title", 66f, TextAlignmentOptions.Center, UiFactory.Cream, FontStyles.Bold).Outlined(0.3f);
            UiFactory.Place(title.Label.rectTransform, new Vector2(0.5f, 1f), new Vector2(1500f, 82f), new Vector2(0f, -12f));
            BuildInstructions();

            ComputeStatMax();
            var strip = UiFactory.HorizontalList(Root, "Columns", 16f, TextAnchor.UpperCenter);
            UiFactory.Place((RectTransform)strip.transform, new Vector2(0.5f, 1f), new Vector2(1712f, 710f), new Vector2(0f, -180f));
            for (int i = 0; i < COLUMNS; i++)
            {
                var cell = UiFactory.Rect("Seat" + (i + 1), strip.transform);
                cell.sizeDelta = new Vector2(416f, 710f);
                var column = columns[i] = BuildColumn(cell, i);
                var rect = (RectTransform)column.Root.transform;
                UiFactory.Place(rect, new Vector2(0.5f, 1f), rect.sizeDelta, Vector2.zero);
                rect.localScale = Vector3.one * 0.92f;
            }

            BuildBar();
        }

        private void BuildInstructions()
        {
            var panel = UiFactory.Panel(Root, "Instructions", "Panel_Dark");
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(1712f, 74f), new Vector2(0f, -94f));
            var row = UiFactory.HorizontalList(panel.transform, "Steps", 16f, TextAnchor.MiddleCenter);
            UiFactory.Stretch((RectTransform)row.transform, 12f);
            joinStep = Instruction(row.transform, "Join", "select.step.join", 470f);
            chooseStep = Instruction(row.transform, "Choose", "select.step.choose", 430f);
            Instruction(row.transform, "Crew", "select.step.crew", 410f);
            startStep = Instruction(row.transform, "Start", "select.step.start", 310f);
        }

        private static LocalizedText Instruction(Transform parent, string name, string key, float width)
        {
            var label = UiFactory.Label(parent, name, key, 30f, TextAlignmentOptions.Center, UiFactory.Cream, FontStyles.Bold);
            label.Label.rectTransform.sizeDelta = new Vector2(width, 58f);
            return label;
        }

        private void ComputeStatMax()
        {
            var catalog = GameCatalog.Instance;
            if (catalog == null)
                return;
            foreach (var c in catalog.characters)
            {
                statMax[0] = Mathf.Max(statMax[0], c.gasCapacity);
                statMax[1] = Mathf.Max(statMax[1], c.puffImpulse);
                statMax[2] = Mathf.Max(statMax[2], c.blastForce);
                statMax[3] = Mathf.Max(statMax[3], c.regenPerSecond);
                statMax[4] = Mathf.Max(statMax[4], c.weight);
            }
        }

        private Column BuildColumn(Transform parent, int index)
        {
            var column = new Column { Index = index };
            var panel = UiFactory.Panel(parent, "Column" + (index + 1), "Panel_Dark");
            panel.rectTransform.sizeDelta = new Vector2(450f, 770f);
            column.Root = panel.gameObject;

            // Marco del color del jugador.
            var palette = GameCatalog.Instance != null ? GameCatalog.Instance.playerPalette : null;
            column.Badge = UiFactory.Picture(panel.transform, "Badge", (Sprite)null, Color.white);
            UiFactory.Place(column.Badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(112f, 112f), new Vector2(-150f, -14f));
            var ring = UiFactory.Picture(panel.transform, "Ring", "Frame_J" + (index + 1), Color.white);
            UiFactory.Place(ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(112f, 112f), new Vector2(-150f, -14f));
            column.Ring = ring;

            // ---- vacío
            column.Empty = UiFactory.Rect("Empty", panel.transform).gameObject;
            UiFactory.Stretch((RectTransform)column.Empty.transform);
            var emptyTag = UiFactory.Label(column.Empty.transform, "Tag", "hud.player_tag", 64f, TextAlignmentOptions.Center, PlayerColor(index), FontStyles.Bold, index + 1).Outlined();
            UiFactory.Region(emptyTag.Label.rectTransform, new Vector2(0f, 0.62f), Vector2.one, new Vector4(20f, 0f, 20f, 40f));
            column.Join = UiFactory.Label(column.Empty.transform, "Join", "select.join.prompt", 42f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold).Outlined();
            UiFactory.Region(column.Join.Label.rectTransform, new Vector2(0f, 0.28f), new Vector2(1f, 0.6f), new Vector4(40f, 0f, 40f, 0f));

            // ---- ocupada
            column.Filled = UiFactory.Rect("Filled", panel.transform).gameObject;
            UiFactory.Stretch((RectTransform)column.Filled.transform);
            var filled = column.Filled.transform;

            column.Tag = UiFactory.Label(filled, "Tag", "hud.player_tag", 54f, TextAlignmentOptions.Left, PlayerColor(index), FontStyles.Bold, index + 1).Outlined();
            TopRow(column.Tag.Label.rectTransform, 18f, 48f, 0.5f, 1f, 20f, 28f);
            column.SeatStatus = UiFactory.Label(filled, "SeatStatus", "select.choosing", 32f, TextAlignmentOptions.MidlineLeft, UiFactory.Cream, FontStyles.Bold);
            TopRow(column.SeatStatus.Label.rectTransform, 66f, 38f, 0.5f, 1f, 20f, 18f);

            column.Pose = UiFactory.Picture(filled, "Pose", (Sprite)null, Color.white);
            UiFactory.Place(column.Pose.rectTransform, new Vector2(0.5f, 1f), new Vector2(210f, 210f), new Vector2(0f, -100f));

            column.Name = UiFactory.Label(filled, "Name", "char.alex.name", 50f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold).Outlined();
            TopRow(column.Name.Label.rectTransform, 318f, 56f);
            column.Role = UiFactory.Label(filled, "Role", "char.alex.role", 28f, TextAlignmentOptions.Center, UiFactory.Gold, FontStyles.Bold);
            TopRow(column.Role.Label.rectTransform, 372f, 38f);

            // Stats en barras.
            for (int s = 0; s < StatKeys.Length; s++)
            {
                float y = 414f + s * 29f;
                var label = UiFactory.Label(filled, "StatLabel" + s, StatKeys[s], 24f, TextAlignmentOptions.MidlineLeft, UiFactory.Cream);
                TopRow(label.Label.rectTransform, y, 28f, 0f, 0.46f, 30f, 0f);
                var back = UiFactory.Picture(filled, "StatBack" + s, "Meter_Back", Color.white, false);
                back.type = Image.Type.Sliced;
                TopRow(back.rectTransform, y + 4f, 20f, 0.46f, 1f, 0f, 30f);
                var fill = UiFactory.Picture(back.transform, "Fill", "Meter_Fill", Color.white, false);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                UiFactory.Stretch(fill.rectTransform);
                column.Bars[s] = fill;
            }
            column.Difficulty = UiFactory.Label(filled, "Difficulty", "char.diff.easy", 24f, TextAlignmentOptions.MidlineLeft, UiFactory.Muted, FontStyles.Bold);
            TopRow(column.Difficulty.Label.rectTransform, 562f, 28f, 0f, 0.46f, 30f, 0f);
            column.Ability = UiFactory.Label(filled, "Ability", "char.alex.ability_name", 26f, TextAlignmentOptions.MidlineRight, UiFactory.Cream, FontStyles.Bold);
            TopRow(column.Ability.Label.rectTransform, 562f, 28f, 0.46f, 1f, 0f, 30f);

            BuildRow(filled, column, ROW_HAT, "Hat", "Icon_Hat_H01_ZooCap", 598f, out column.HatIcon, out column.HatValue);
            BuildRow(filled, column, ROW_GAS, "Gas", "Icon_Gas_G01_Classic", 650f, out column.GasIcon, out column.GasValue);
            // La fila del personaje se resalta alrededor de la pose.
            var charHighlight = UiFactory.Picture(filled, "CharHighlight", "Panel_Inset", new Color(1f, 0.85f, 0.3f, 0.35f), false);
            charHighlight.type = Image.Type.Sliced;
            UiFactory.Place(charHighlight.rectTransform, new Vector2(0.5f, 1f), new Vector2(400f, 250f), new Vector2(0f, -88f));
            charHighlight.transform.SetSiblingIndex(0);
            column.RowHighlight[ROW_CHARACTER] = charHighlight;

            column.ReadyButton = UiFactory.MakeButton(filled, "Ready", "ui.confirm", ButtonStyle.Green, new Vector2(300f, 70f), null, 36f);
            UiFactory.Place((RectTransform)column.ReadyButton.transform, new Vector2(1f, 0f), new Vector2(200f, 52f), new Vector2(-24f, 12f));
            column.ReadyLabel = column.ReadyButton.GetComponentInChildren<LocalizedText>();
            UiFactory.Region(column.ReadyLabel.Label.rectTransform, Vector2.zero, Vector2.one, new Vector4(12f, 9f, 12f, 9f));
            int captured = index;
            column.ReadyButton.onClick.AddListener(() => ToggleReady(columns[captured]));
            column.ReadyButton.navigation = new Navigation { mode = Navigation.Mode.None };

            // Control doble (docs/02 §13): solo para quien juega con mando. Abajo a la izquierda, junto a "Listo".
            column.DualButton = UiFactory.MakeButton(filled, "Dual", null, ButtonStyle.Blue, new Vector2(196f, 52f), null, 26f);
            UiFactory.Place((RectTransform)column.DualButton.transform, new Vector2(0f, 0f), new Vector2(196f, 52f), new Vector2(24f, 12f));
            column.DualButton.navigation = new Navigation { mode = Navigation.Mode.None };
            column.DualLabel = UiFactory.Label(column.DualButton.transform, "Label", "select.dual", 26f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold).Outlined();
            UiFactory.Region(column.DualLabel.Label.rectTransform, Vector2.zero, Vector2.one, new Vector4(8f, 4f, 8f, 4f));
            column.RowHighlight[ROW_DUAL] = column.DualButton.image;
            column.DualButton.onClick.AddListener(() => ToggleDual(columns[captured]));



            column.TakenNote = UiFactory.Label(filled, "Taken", "select.taken", 24f, TextAlignmentOptions.Center, UiFactory.Gold, FontStyles.Bold).gameObject;
            UiFactory.Place(column.TakenNote.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(300f, 36f), new Vector2(0f, -290f));
            column.TakenNote.SetActive(false);
            return column;
        }

        private static void BuildRow(Transform parent, Column column, int row, string name, string iconSprite, float yTop, out Image icon, out LocalizedText value)
        {
            var background = UiFactory.Panel(parent, name + "Row", "Panel_Inset");
            TopRow(background.rectTransform, yTop, 48f, 0f, 1f, 30f, 30f);
            background.raycastTarget = false;
            column.RowHighlight[row] = background;
            icon = UiFactory.Picture(background.transform, "Icon", iconSprite, Color.white);
            UiFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 40f), new Vector2(16f, 0f));
            value = UiFactory.Label(background.transform, "Value", "shop.hat.zoo_cap", 26f, TextAlignmentOptions.MidlineLeft, UiFactory.Ink, FontStyles.Bold);
            UiFactory.Region(value.Label.rectTransform, Vector2.zero, Vector2.one, new Vector4(66f, 2f, 14f, 2f));
        }

        // Franja horizontal que arranca a 'top' px del borde de arriba; xMin/xMax en fracción del ancho, márgenes en px.
        private static void TopRow(RectTransform rect, float top, float height, float xMin = 0f, float xMax = 1f, float padLeft = 20f, float padRight = 20f)
        {
            rect.anchorMin = new Vector2(xMin, 1f);
            rect.anchorMax = new Vector2(xMax, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(padLeft, -top - height);
            rect.offsetMax = new Vector2(-padRight, -top);
        }

        private void BuildBar()
        {
            var row = UiFactory.HorizontalList(Root, "Bar", 14f, TextAnchor.MiddleCenter);
            UiFactory.Place((RectTransform)row.transform, new Vector2(0.5f, 0f), new Vector2(1712f, 90f), new Vector2(0f, 24f));
            random = BarButton(row.transform, "Random", "ui.random", ButtonStyle.Blue, 194f, RandomizeLeader);
            addBot = BarButton(row.transform, "AddBot", "select.add_bot", ButtonStyle.Blue, 210f, () => AddBot());
            removeBot = BarButton(row.transform, "RemoveBot", "select.remove_bot", ButtonStyle.Blue, 210f, () => RemoveBot());
            difficultyButton = BarButton(row.transform, "Difficulty", null, ButtonStyle.Blue, 368f, CycleDifficulty);
            difficultyLabel = UiFactory.Label(difficultyButton.transform, "Label", "stat.difficulty", 31f, TextAlignmentOptions.Center, Color.white, FontStyles.Bold).Outlined();
            UiFactory.Region(difficultyLabel.Label.rectTransform, Vector2.zero, Vector2.one, new Vector4(18f, 18f, 18f, 12f));
            back = BarButton(row.transform, "Back", "ui.back", ButtonStyle.Red, 154f, LeaveLobby);
            solo = BarButton(row.transform, "Solo", "select.solo", ButtonStyle.Green, 232f, PlaySolo);
            start = BarButton(row.transform, "Start", "select.start", ButtonStyle.Green, 250f, RequestStart);
            bar = new[] { random, addBot, removeBot, difficultyButton, back, solo, start };
            foreach (var button in bar)
                button.navigation = new Navigation { mode = Navigation.Mode.None };

            status = UiFactory.Label(Root, "Status", "select.status.join", 36f, TextAlignmentOptions.Center, UiFactory.Gold, FontStyles.Bold).Outlined();
            UiFactory.Place(status.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(1712f, 64f), new Vector2(0f, 119f));
        }

        private static Button BarButton(Transform parent, string name, string key, ButtonStyle style, float width,
            UnityEngine.Events.UnityAction action) =>
            UiFactory.MakeButton(parent, name, key, style, new Vector2(width, 78f), action, 34f);

        private static Color PlayerColor(int index)
        {
            var palette = GameCatalog.Instance != null ? GameCatalog.Instance.playerPalette : null;
            return palette != null && palette.colors != null && palette.colors.Length > 0 ? palette.Get(index) : Color.white;
        }

        // ---------------------------------------------------------------- ciclo de vida
        public override void OnShow()
        {
            proceeding = false;
            startTimer = -1f;
            barIndex = 1;
            foreach (var column in columns)
            {
                column.Ready = false;
                column.Row = ROW_CHARACTER;
                column.Slot = null;
                column.Character = null;
            }

            if (Services.IsReady && Services.Session != null)
            {
                var session = Services.Session;
                var catalog = GameCatalog.Instance;
                var saved = catalog != null && Services.Progression != null ? catalog.FindDifficulty(Services.Progression.Data.settings.difficulty) : null;
                if (saved != null)
                    session.Difficulty = saved;

                // Los bots de una vuelta anterior no se heredan.
                for (int i = session.Players.Count - 1; i >= 0; i--)
                {
                    if (session.Players[i].IsBot)
                        session.RemovePlayer(session.Players[i]);
                }
                foreach (var slot in session.Players)
                    Bind(slot);

                Localization.Changed -= Refresh;
                Localization.Changed += Refresh;
                if (Services.InputHub != null)
                {
                    Services.InputHub.EnableJoining();
                    if (!subscribed)
                    {
                        Services.InputHub.PlayerJoined += OnPlayerJoined;
                        Services.InputHub.PlayerLeft += OnPlayerLeft;
                        subscribed = true;
                    }
                }
            }
            InputSystem.onDeviceChange += OnDeviceChanged;
            Refresh();
        }

        protected override void Teardown()
        {
            Localization.Changed -= Refresh;
            InputSystem.onDeviceChange -= OnDeviceChanged;
            if (subscribed && Services.IsReady && Services.InputHub != null)
            {
                Services.InputHub.PlayerJoined -= OnPlayerJoined;
                Services.InputHub.PlayerLeft -= OnPlayerLeft;
                subscribed = false;
            }
        }

        public override void OnHide()
        {
            Localization.Changed -= Refresh;
            InputSystem.onDeviceChange -= OnDeviceChanged;
            if (Services.IsReady && Services.InputHub != null)
            {
                Services.InputHub.DisableJoining();
                if (subscribed)
                {
                    Services.InputHub.PlayerJoined -= OnPlayerJoined;
                    Services.InputHub.PlayerLeft -= OnPlayerLeft;
                    subscribed = false;
                }
            }
            SetUiMaps(false);
            if (!proceeding)
            {
                RemoveBots();
                RemoveDualControls();
            }
        }

        private void OnDeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (device is Keyboard || device is Gamepad)
                RefreshPrompts();
        }

        private void OnPlayerJoined(PlayerSlot slot)
        {
            Bind(slot);
            Refresh();
        }

        private void OnPlayerLeft(PlayerSlot slot)
        {
            foreach (var column in columns)
            {
                if (column.Slot == slot)
                {
                    column.Slot = null;
                    column.Character = null;
                    column.Ready = false;
                    column.Row = ROW_CHARACTER;
                }
            }
            startTimer = -1f;
            Refresh();
        }

        // Asigna un lugar de la partida a la columna de su índice y le da el primer personaje libre.
        private void Bind(PlayerSlot slot)
        {
            if (slot.Index < 0 || slot.Index >= COLUMNS)
                return;
            var column = columns[slot.Index];
            column.Slot = slot;
            column.Navigate = null;
            column.Submit = null;
            column.Cancel = null;
            column.Pad = null;
            column.Ready = slot.IsBot;
            column.Arm = ARM_TIME;
            column.Row = ROW_CHARACTER;
            column.RowBeforeReady = ROW_CHARACTER;
            column.HeldX = column.HeldY = 0;
            column.Character = slot.Character != null && !IsTaken(slot.Character, column) ? slot.Character : FirstFreeCharacter(column);
            slot.Character = column.Character;
            if (slot.Input != null && !slot.IsBot)
            {
                var map = slot.Input.actions.FindActionMap("UI");
                if (map != null)
                {
                    map.Enable();
                    column.Navigate = map.FindAction("Navigate");
                    column.Submit = map.FindAction("Submit");
                    column.Cancel = map.FindAction("Cancel");
                }
                foreach (var device in slot.Input.devices)
                {
                    if (device is Gamepad pad)
                        column.Pad = pad;
                }
            }
        }

        private void SetUiMaps(bool enabled)
        {
            foreach (var column in columns)
            {
                if (column.Slot == null || column.Slot.Input == null || column.IsBot)
                    continue;
                var map = column.Slot.Input.actions.FindActionMap("UI");
                if (map == null)
                    continue;
                if (enabled) map.Enable(); else map.Disable();
            }
        }

        // ---------------------------------------------------------------- personajes
        private CharacterData[] AllCharacters => GameCatalog.Instance != null ? GameCatalog.Instance.characters : new CharacterData[0];

        private bool IsTaken(CharacterData character, Column except)
        {
            foreach (var column in columns)
            {
                if (column != except && column.Character == character && column.Slot != null)
                    return true;
            }
            return false;
        }

        private CharacterData FirstFreeCharacter(Column column)
        {
            foreach (var character in AllCharacters)
            {
                if (!IsTaken(character, column))
                    return character;
            }
            return AllCharacters.Length > 0 ? AllCharacters[0] : null;
        }

        // Siguiente personaje que nadie más tiene (con vuelta al principio).
        public void CycleCharacter(Column column, int direction)
        {
            var all = AllCharacters;
            if (all.Length == 0 || column.Slot == null)
                return;
            var selected = NextCharacter(all, column.Character, direction, candidate => IsTaken(candidate, column));
            if (selected != null)
                SetCharacter(column, selected);
        }

        internal static CharacterData NextCharacter(CharacterData[] all, CharacterData current,
            int direction, System.Predicate<CharacterData> isTaken)
        {
            int start = System.Array.IndexOf(all, current);
            if (start < 0 && direction < 0)
                start = 0;
            for (int step = 1; step <= all.Length; step++)
            {
                var candidate = all[((start + direction * step) % all.Length + all.Length) % all.Length];
                if (!isTaken(candidate))
                    return candidate;
            }
            return null;
        }

        internal Column BuildOnlinePreview(Transform parent)
        {
            var column = BuildColumn(parent, 0);
            column.Empty.SetActive(false);
            column.Filled.SetActive(true);
            column.ReadyButton.gameObject.SetActive(false);
            column.DualButton.gameObject.SetActive(false);
            column.SeatStatus.gameObject.SetActive(false);
            column.TakenNote.SetActive(false);
            column.RowHighlight[ROW_CHARACTER].gameObject.SetActive(false);
            column.HatIcon.transform.parent.gameObject.SetActive(false);
            column.GasIcon.transform.parent.gameObject.SetActive(false);
            return column;
        }

        internal void ShowOnlinePreview(Column column, CharacterData character, int seat)
        {
            int displaySeat = Mathf.Max(0, seat);
            column.Tag.SetKey("hud.player_tag", displaySeat + 1);
            column.Tag.Label.color = PlayerColor(displaySeat);
            column.Ring.sprite = UiFactory.Sprite("Frame_J" + (displaySeat + 1));
            column.Ring.enabled = seat >= 0;
            if (character != null)
                RenderCharacter(column, character);
            if (seat < 0 || character == null)
                CharacterPortrait.Apply(column.Badge, null);
        }

        public void SetCharacter(Column column, CharacterData character)
        {
            column.Character = character;
            if (column.Slot != null)
                column.Slot.Character = character;
            Refresh();
        }

        private void RandomizeLeader()
        {
            var leader = FirstHuman();
            if (leader == null)
                return;
            var free = new List<CharacterData>();
            foreach (var character in AllCharacters)
            {
                if (!IsTaken(character, leader))
                    free.Add(character);
            }
            if (free.Count > 0)
            {
                leader.Ready = false;
                leader.Row = ROW_CHARACTER;
                ClearBarSelection();
                SetCharacter(leader, free[Random.Range(0, free.Count)]);
            }
        }

        private Column FirstHuman()
        {
            foreach (var column in columns)
            {
                if (column.IsOccupied && !column.IsBot && !IsPartner(column))
                    return column;
            }
            return null;
        }

        // ---------------------------------------------------------------- bots y dificultad
        public bool AddBot()
        {
            foreach (var column in columns)
            {
                if (column.IsOccupied)
                    continue;
                bool added = AddBotAt(column.Index);
                if (added)
                    Refresh();
                return added;
            }
            return false;
        }

        private bool AddBotAt(int index)
        {
            var column = columns[index];
            if (!Services.IsReady || Services.Session == null || column.IsOccupied)
                return false;
            var character = FirstFreeCharacter(column);
            if (character == null)
                return false;
            var slot = new PlayerSlot(index, PlayerColor(index), null, null) { IsBot = true, Character = character };
            Services.Session.AddPlayer(slot);
            Bind(slot);
            return true;
        }

        public bool RemoveBot()
        {
            for (int i = COLUMNS - 1; i >= 0; i--)
            {
                var column = columns[i];
                if (!column.IsBot)
                    continue;
                Services.Session.RemovePlayer(column.Slot);

                column.Slot = null;
                column.Character = null;
                column.Ready = false;
                startTimer = -1f;
                Refresh();
                return true;
            }
            return false;
        }

        private void RemoveDualControls()
        {
            if (!Services.IsReady || Services.InputHub == null)
                return;
            foreach (var column in columns)
            {
                if (column.Slot != null && column.Slot.Partner != null)
                    Services.InputHub.DisableDualControl(column.Slot);
            }
        }

        private void RemoveBots()
        {
            if (!Services.IsReady)
                return;
            foreach (var column in columns)
            {
                if (column.IsBot)
                {
                    Services.Session.RemovePlayer(column.Slot);
                    column.Slot = null;
                }
            }

        }

        public void CycleDifficulty()
        {
            var catalog = GameCatalog.Instance;
            if (catalog == null || catalog.difficulties.Length == 0 || !Services.IsReady)
                return;
            int index = System.Array.IndexOf(catalog.difficulties, Services.Session.Difficulty);
            var next = catalog.difficulties[(index + 1) % catalog.difficulties.Length];
            Services.Session.Difficulty = next;
            // Elegida a mano: el Espejo ya no tiene que devolver la de antes.
            Services.Session.DifficultyBeforeMirror = null;
            if (Services.Progression != null)
            {
                Services.Progression.Data.settings.difficulty = next.id;
                Services.Progression.Save();
            }
            Refresh();
        }

        // ---------------------------------------------------------------- listo / salir
        // El segundo animal de un control doble no tiene mando propio: sigue al dueño (que elige su personaje en la fila "Doble").
        public bool IsPartner(Column column)
        {
            if (column.Slot == null)
                return false;
            foreach (var other in columns)
            {
                if (other.Slot != null && other.Slot.Partner == column.Slot)
                    return true;
            }
            return false;
        }

        private Column PartnerColumn(Column owner)
        {
            if (owner.Slot == null || owner.Slot.Partner == null)
                return null;
            foreach (var other in columns)
            {
                if (other.Slot == owner.Slot.Partner)
                    return other;
            }
            return null;
        }

        private bool CanDual(Column column) => column.IsOccupied && !column.IsBot && !IsPartner(column) && InputHub.SupportsDualControl(column.Slot);

        // Activa o desactiva el control doble de este mando: aparece (o se va) un segundo animal en la siguiente columna libre.
        public bool ToggleDual(Column column)
        {
            if (!Services.IsReady || Services.InputHub == null || !CanDual(column))
                return false;
            if (column.Slot.Partner == null)
            {
                var partner = Services.InputHub.EnableDualControl(column.Slot);
                if (partner == null)
                    return false;
                Bind(partner);
            }
            else
            {
                var partnerColumn = PartnerColumn(column);
                Services.InputHub.DisableDualControl(column.Slot);
                if (partnerColumn != null)
                {
                    partnerColumn.Slot = null;
                    partnerColumn.Character = null;
                    partnerColumn.Ready = false;
                    partnerColumn.Row = ROW_CHARACTER;
                }
            }
            startTimer = -1f;
            Refresh();
            return true;
        }

        public void ToggleReady(Column column)
        {
            if (!column.IsOccupied || column.IsBot || IsPartner(column))
                return;
            if (proceeding || IsStarting)
                return;
            column.Ready = !column.Ready;
            if (!column.Ready)
            {
                column.Row = column.RowBeforeReady;
                if (FirstHuman() == column)
                    ClearBarSelection();
            }
            Refresh();
            if (column.Ready && FirstHuman() == column)
            {
                column.RowBeforeReady = column.Row;
                column.Row = ROW_BAR;
                barIndex = CanStart ? START_BUTTON_INDEX : 1;
                SelectBar();
            }
        }

        public void LeaveLobby()
        {
            App.Back();
        }

        private void LeaveColumn(Column column)
        {
            if (column.Slot == null || column.IsBot)
                return;
            // El anfitrión (J1) sale de la pantalla; los demás dejan su lugar.
            if (column.Index == FirstHuman().Index)
            {
                LeaveLobby();
                return;
            }
            if (Services.InputHub != null)
                Services.InputHub.RemovePlayer(column.Slot);
        }

        // ---------------------------------------------------------------- entrada por jugador
        private void Update()
        {
            foreach (var column in columns)
            {
                if (column.Slot == null)
                    continue;
                column.Arm -= Time.unscaledDeltaTime;
                if (column.Slot.Input != null && !column.IsBot && !proceeding && !IsStarting && column.Arm <= 0f)
                    Poll(column);
            }

            // Tras la orden de empezar, la tripulación queda visible un momento antes de salir.
            if (startTimer >= 0f && !proceeding)
            {
                startTimer += Time.unscaledDeltaTime;
                if (startTimer >= START_DELAY)
                    Proceed();
            }
            UpdateHighlights();
        }

        private void Poll(Column column)
        {
            bool leader = FirstHuman() == column;
            if (leader && column.Pad != null && column.Pad.startButton.wasPressedThisFrame)
            {
                RequestStart();
                return;
            }

            if (column.Navigate == null || column.Submit == null || column.Cancel == null)
                return;

            var value = column.Navigate.ReadValue<Vector2>();
            int x = value.x > STICK ? 1 : value.x < -STICK ? -1 : 0;
            int y = value.y > STICK ? -1 : value.y < -STICK ? 1 : 0;
            int moveX = Edge(ref column.HeldX, x, column);
            int moveY = Edge(ref column.HeldY, y, column);

            if (moveY != 0)
                MoveRow(column, moveY, leader);
            if (moveX != 0)
                MoveHorizontal(column, moveX);

            if (column.Submit.WasPressedThisFrame())
                Submit(column, leader);
            if (column.Cancel.WasPressedThisFrame())
                CancelPressed(column);
        }

        private int Edge(ref int held, int now, Column column)
        {
            if (now == 0)
            {
                held = 0;
                return 0;
            }
            if (now != held)
            {
                held = now;
                column.Repeat = Time.unscaledTime + REPEAT_DELAY;
                return now;
            }
            if (Time.unscaledTime >= column.Repeat)
            {
                column.Repeat = Time.unscaledTime + REPEAT_RATE;
                return now;
            }
            return 0;
        }

        private void MoveRow(Column column, int step, bool leader)
        {
            if (column.Ready)
                return;
            int max = leader ? ROW_BAR : CanDual(column) ? ROW_DUAL : ROW_GAS;
            int row = Mathf.Clamp(column.Row + step, ROW_CHARACTER, max);
            if (row == ROW_DUAL && !CanDual(column))
                row = Mathf.Clamp(row + step, ROW_CHARACTER, max);
            column.Row = row;
            if (column.Row == ROW_BAR)
                SelectBar();
            else
                ClearBarSelection();
        }

        private void MoveHorizontal(Column column, int step)
        {
            if (column.Ready && column.Row != ROW_BAR)
                return;
            switch (column.Row)
            {
                case ROW_CHARACTER:
                    CycleCharacter(column, step);
                    break;
                case ROW_HAT:
                    CycleCosmetic(column, CosmeticCategory.Hat, step, true);
                    break;
                case ROW_GAS:
                    CycleCosmetic(column, CosmeticCategory.Gas, step, false);
                    break;
                case ROW_DUAL:
                    // Con el segundo animal activo, izquierda/derecha cambian su personaje.
                    var partnerColumn = PartnerColumn(column);
                    if (partnerColumn != null)
                        CycleCharacter(partnerColumn, step);
                    break;
                case ROW_BAR:
                    barIndex = Mathf.Clamp(barIndex + step, 0, bar.Length - 1);
                    SelectBar();
                    break;
            }
        }

        private void Submit(Column column, bool leader)
        {
            if (column.Row == ROW_DUAL && !column.Ready)
            {
                ToggleDual(column);
                return;
            }
            if (column.Row == ROW_BAR && leader)
            {
                if (bar[barIndex].interactable)
                    bar[barIndex].onClick.Invoke();
                return;
            }
            ToggleReady(column);
        }

        private void CancelPressed(Column column)
        {
            if (column.Ready)
            {
                ToggleReady(column);
                return;
            }
            if (column.Row == ROW_BAR)
            {
                column.Row = CanDual(column) ? ROW_DUAL : ROW_GAS;
                ClearBarSelection();
                return;
            }
            LeaveColumn(column);
        }

        private void SelectBar()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(bar[barIndex].gameObject);
        }

        private void ClearBarSelection()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        // ---------------------------------------------------------------- cosméticos
        public void CycleCosmetic(Column column, CosmeticCategory category, int step, bool allowNone)
        {
            var service = Services.Cosmetics;
            if (service == null || column.Slot == null)
                return;
            var options = new List<CosmeticData>();
            if (allowNone)
                options.Add(null);
            options.AddRange(service.OwnedIn(category));
            if (options.Count <= 1)
                return;
            string equipped = service.Equipped(column.Slot.Index, category);
            int current = options.FindIndex(o => o != null && o.id == equipped);
            if (current < 0)
                current = 0;
            var next = options[((current + step) % options.Count + options.Count) % options.Count];
            service.Equip(column.Slot.Index, category, next);
            Refresh();
        }

        // ---------------------------------------------------------------- avanzar
        public void PlaySolo()
        {
            if (!CanStart)
                return;
            LobbySelection.FillVacancies(seats, index => AddBotAt(index));
            RequestStart();
        }

        public void RequestStart()
        {
            if (!CanStart)
                return;
            startTimer = 0f;
            Refresh();
        }

        private void Proceed()
        {
            proceeding = true;
            SetUiMaps(false);
            foreach (var column in columns)
            {
                if (column.Slot == null)
                    continue;
                column.Slot.Character = column.Character;
                column.Slot.IsReady = true;
                if (Services.Cosmetics != null)
                    Services.Cosmetics.Apply(column.Slot);
            }
            // Fiesta (docs/06 §1): de la sala a los minijuegos, con los puntos en cero.
            if (Services.IsReady && Services.Session.ModeId == Progression.ProgressionRules.MODE_PARTY)
            {
                Modes.PartyCup.Reset();
                App.Push<PartySelectScreen>();
                return;
            }
            // Carrera por Equipos (docs/06 §1): de la sala al reparto de equipos y pistas.
            if (Services.IsReady && Services.Session.ModeId == Progression.ProgressionRules.MODE_TEAM_RACE)
            {
                App.Push<TeamRaceScreen>();
                return;
            }
            // Infinito y Desafío Diario (docs/06 §1): de la sala directo al río.
            if (Services.IsReady && EndlessLauncher.Play(Services.Session.ModeId))
                return;
            if (Services.IsReady && Services.Session.ModeId == Progression.ProgressionRules.MODE_STORY)
                StoryFlow.PlayUnseen(StoryMoments.Intro, OpenWorldMap);
            else
                OpenWorldMap();
        }

        private void OpenWorldMap() => App.Push<WorldMapScreen>();

        // ---------------------------------------------------------------- pintar
        public void Refresh()
        {
            foreach (var column in columns)
            {
                bool occupied = column.IsOccupied;
                bool partner = occupied && IsPartner(column);
                seats[column.Index] = !occupied ? LobbySelection.Seat.Empty : column.IsBot ? LobbySelection.Seat.Bot :
                    partner ? LobbySelection.Seat.Partner : column.Ready ? LobbySelection.Seat.Ready : LobbySelection.Seat.Choosing;
                column.Empty.SetActive(!occupied);
                column.Filled.SetActive(occupied);
                column.Ring.gameObject.SetActive(occupied);
                if (!occupied || column.Character == null)
                    CharacterPortrait.Apply(column.Badge, null);
                if (!occupied)
                    continue;

                var character = column.Character;
                column.ReadyButton.gameObject.SetActive(!column.IsBot && !partner);
                column.ReadyButton.interactable = !IsStarting;
                column.SeatStatus.SetKey(SeatStatusKey(seats[column.Index]));
                column.SeatStatus.Label.fontStyle = column.IsBot ? FontStyles.Bold | FontStyles.UpperCase : FontStyles.Bold;
                column.SeatStatus.Label.color = column.Ready ? UiFactory.Gold : UiFactory.Cream;
                if (column.Ready)
                    column.ReadyLabel.SetKey("select.change");
                else if (!partner && !column.IsBot)
                    column.ReadyLabel.SetKey("ui.confirm");
                bool canDual = CanDual(column);
                column.DualButton.gameObject.SetActive(canDual);
                if (canDual)
                {
                    column.DualLabel.SetKey("select.dual", Localized(column.Slot.Partner != null ? "ui.yes" : "ui.no"));
                    column.DualButton.interactable = !IsStarting && (column.Slot.Partner != null || FreeSlots() > 0);
                }
                column.ReadyButton.image.color = column.Ready ? new Color(0.65f, 1f, 0.65f) : Color.white;

                if (character != null)
                    RenderCharacter(column, character);
                RefreshCosmeticRow(column, CosmeticCategory.Hat, column.HatIcon, column.HatValue, "Icon_Hat_H01_ZooCap", true);
                RefreshCosmeticRow(column, CosmeticCategory.Gas, column.GasIcon, column.GasValue, "Icon_Gas_G01_Classic", false);
            }

            if (difficultyLabel != null && Services.IsReady && Services.Session.Difficulty != null)
                difficultyLabel.SetKey("select.difficulty_format", Localized(Services.Session.Difficulty.NameKey));
            readiness = LobbySelection.Evaluate(seats);
            int free = FreeSlots();
            start.interactable = solo.interactable = CanStart;
            random.interactable = !IsStarting && FirstHuman() != null;
            back.interactable = difficultyButton.interactable = !IsStarting;
            removeBot.interactable = !IsStarting && BotCount > 0;
            addBot.interactable = !IsStarting && free > 0;
            if (Services.IsReady && Services.InputHub != null)
            {
                if (free > 0 && !IsStarting && !proceeding)
                    Services.InputHub.EnableJoining();
                else
                    Services.InputHub.DisableJoining();
            }
            RefreshPrompts();
        }

        private void RenderCharacter(Column column, CharacterData character)
        {
            CharacterPortrait.Apply(column.Badge, character);
            column.Pose.sprite = UiFactory.Sprite("Select_" + character.id);
            column.Pose.enabled = column.Pose.sprite != null;
            column.Name.SetKey(character.NameKey);
            column.Role.SetKey(character.KeyBase + ".role");
            column.Ability.SetKey(character.KeyBase + ".ability_name");
            column.Difficulty.SetKey(DifficultyKey(character.id));
            SetBar(column, 0, character.gasCapacity);
            SetBar(column, 1, character.puffImpulse);
            SetBar(column, 2, character.blastForce);
            SetBar(column, 3, character.regenPerSecond);
            SetBar(column, 4, character.weight);
        }

        private static string Localized(string key) => LocalizedText.Table != null ? LocalizedText.Table.Get(key) : key;

        private int FreeSlots()
        {
            int free = 0;
            foreach (var column in columns)
                free += column.IsOccupied ? 0 : 1;
            return free;
        }

        private void SetBar(Column column, int stat, float value)
        {
            column.Bars[stat].fillAmount = statMax[stat] > 0f ? Mathf.Clamp01(value / statMax[stat]) : 0f;
        }

        private static string DifficultyKey(string characterId)
        {
            switch (characterId)
            {
                case "Alex": return "char.diff.easy";
                case "Julien": return "char.diff.hard";
                default: return "char.diff.medium";
            }
        }

        private void RefreshCosmeticRow(Column column, CosmeticCategory category, Image icon, LocalizedText value, string fallbackIcon, bool allowNone)
        {
            var service = Services.Cosmetics;
            var catalog = GameCatalog.Instance;
            string equipped = service != null && column.Slot != null ? service.Equipped(column.Slot.Index, category) : string.Empty;
            var item = catalog != null && !string.IsNullOrEmpty(equipped) ? catalog.FindCosmetic(equipped) : null;
            if (item != null)
            {
                icon.sprite = item.icon;
                icon.enabled = item.icon != null;
                value.SetKey(item.nameKey);
            }
            else
            {
                icon.enabled = false;
                value.SetKey("select.none");
            }
        }

        private void UpdateHighlights()
        {
            foreach (var column in columns)
            {
                if (!column.IsOccupied)
                    continue;
                bool human = !column.IsBot;
                for (int row = 0; row < ROW_BAR; row++)
                {
                    var highlight = column.RowHighlight[row];
                    bool active = human && column.Row == row && !column.Ready;
                    if (row == ROW_CHARACTER)
                    {
                        highlight.color = active ? new Color(1f, 0.85f, 0.3f, 0.3f) : new Color(1f, 1f, 1f, 0f);
                    }
                    else
                    {
                        highlight.color = active ? new Color(1f, 0.88f, 0.45f, 1f) : Color.white;
                    }
                }
                column.TakenNote.SetActive(false);
            }
        }
    }
}
