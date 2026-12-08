using GasSafari.Online;
using GasSafari.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GasSafari.UI
{
    public sealed class OnlineRoomScreen : MenuScreen
    {
        private const float Width = 760f;
        private readonly LocalizedText[] roster = new LocalizedText[NetRoomLobby.Capacity];
        private NetSession session;
        private RectTransform entry;
        private RectTransform room;
        private TMP_InputField code;
        private LocalizedText roomCode;
        private LocalizedText status;
        private LocalizedText guide;
        private Button create;
        private Button join;
        private Button back;
        private Button copy;
        private Button leave;
        private bool wasBusy;
        private OnlineRoomControls controls;

        internal LocalizedText Guide => guide;
        internal bool PreferCode { get; set; }
        internal bool AllowCreate { get; set; } = true;
        public override Selectable FirstSelected => room.gameObject.activeSelf ? copy : PreferCode || !AllowCreate ? code : create;

        protected override void Build()
        {
            var title = UiFactory.Label(Root, "Title", "online.title", 74f, style: FontStyles.Bold).Outlined(0.3f);
            Place(title.Label.rectTransform, 920f, 110f, 345f);
            status = UiFactory.Label(Root, "Status", null, 38f, color: UiFactory.Gold).Outlined();
            Place(status.Label.rectTransform, 1300f, 110f, -345f);
            // Una sola línea de alto: el autoajuste de LocalizedText achica la letra en vez de partir los pasos.
            guide = UiFactory.Label(Root, "Guide", null, 34f, color: UiFactory.Cream).Outlined();
            Place(guide.Label.rectTransform, 1640f, 58f, -440f);

            entry = UiFactory.Rect("Entry", Root);
            UiFactory.Stretch(entry);
            create = AddButton(entry, "Create", "mode.select.create_room", ButtonStyle.Green, 170f, () => _ = session.CreateAsync());
            code = BuildCodeField();
            join = AddButton(entry, "Join", "mode.select.join_room", ButtonStyle.Blue, -52f, () => _ = session.JoinAsync(code.text));
            back = AddButton(entry, "Back", "ui.back", ButtonStyle.Red, -167f, () => HandleCancel());
            UiFactory.LinkVertical(create, code, join, back);

            room = UiFactory.Rect("Room", Root);
            UiFactory.Stretch(room);
            roomCode = UiFactory.Label(room, "RoomCode", null, 62f, color: UiFactory.Gold, style: FontStyles.Bold).Outlined();
            PlaceRoom(roomCode.Label.rectTransform, 850f, 78f, 241f);
            copy = AddButton(room, "Copy", "online.copy", ButtonStyle.Blue, 123f,
                () => GUIUtility.systemCopyBuffer = session.RoomCode);
            PlaceRoom((RectTransform)copy.transform, 570f, 65f, 168f);
            var heading = UiFactory.Label(room, "Players", "online.players", 34f, style: FontStyles.Bold).Outlined();
            PlaceRoom(heading.Label.rectTransform, Width, 50f, 105f);
            for (int index = 0; index < roster.Length; index++)
            {
                roster[index] = UiFactory.Label(room, "Player" + index, null, 34f).Outlined();
                PlaceRoom(roster[index].Label.rectTransform, Width, 45f, 52f - 45f * index);
            }
            leave = AddButton(room, "Leave", "online.leave", ButtonStyle.Red, -245f, () => _ = session.LeaveAsync());
            PlaceRoom((RectTransform)leave.transform, 570f, 64f, -295f);
            controls = new OnlineRoomControls(App.Get<LobbyScreen>(), room, () => session.Match);
            room.gameObject.SetActive(false);
        }

        private TMP_InputField BuildCodeField()
        {
            var background = UiFactory.Panel(entry, "Code");
            Place(background.rectTransform, Width, 90f, 58f);
            var viewport = UiFactory.Rect("Viewport", background.transform);
            UiFactory.Stretch(viewport, 14f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var text = UiFactory.Rect("Text", viewport).gameObject.AddComponent<TextMeshProUGUI>();
            if (UiSkin.Instance != null && UiSkin.Instance.Font != null)
                text.font = UiSkin.Instance.Font;
            text.fontSize = 42f;
            text.color = UiFactory.Ink;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.richText = false;
            var hint = UiFactory.Label(viewport, "Hint", "online.code_hint", 38f, color: UiFactory.Ink);
            UiFactory.Stretch(text.rectTransform);
            UiFactory.Stretch(hint.Label.rectTransform);

            var field = background.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = viewport;
            field.textComponent = text;
            field.placeholder = hint.Label;
            field.richText = false;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.onSubmit.AddListener(value => _ = session.JoinAsync(value));
            return field;
        }

        public override void OnShow()
        {
            session = NetSession.GetOrCreate();
            session.ClearStatus();
            session.Changed += Refresh;
            controls.Reset();
            create.gameObject.SetActive(AllowCreate);
            Refresh();
        }

        public override void OnHide() => Teardown();

        protected override void Teardown()
        {
            if (session != null)
                session.Changed -= Refresh;
        }

        public override bool HandleCancel()
        {
            if (session.IsBusy)
                return true;
            if (session.RoomCode != null)
                _ = session.LeaveAsync();
            else
                App.Back();
            return true;
        }

        private void Refresh()
        {
            bool inRoom = session.RoomCode != null;
            bool viewChanged = room.gameObject.activeSelf != inRoom;
            room.gameObject.SetActive(inRoom);
            entry.gameObject.SetActive(!inRoom);
            var match = session.Match;
            if (inRoom && !match.IsInRoom)
                status.SetKey("online.loading");
            else if (inRoom && !match.IsHost && session.StatusKey == "online.connected")
                status.SetKey("online.ping", match.Ping);
            else
                status.SetKey(session.StatusKey);
            guide.SetKey(OnlineRoomGuide.Key(inRoom, match.IsHost, AllowCreate && !PreferCode), OnlineRoomGuide.Humans(match.Roster),
                NetRoomLobby.Capacity);
            create.interactable = join.interactable = back.interactable = code.interactable =
                copy.interactable = leave.interactable = !session.IsBusy;

            if (inRoom)
            {
                roomCode.SetKey("online.room_code", session.RoomCode);
                var characters = GameCatalog.Instance.characters;
                for (int index = 0; index < roster.Length; index++)
                {
                    ulong owner = match.Roster.OwnerAt(index);
                    byte character = match.Roster.CharacterAt(index);
                    if (owner == OnlineRoster.EmptyOwner)
                    {
                        roster[index].SetKey("online.bot_slot");
                        continue;
                    }

                    bool local = index == match.LocalSeat;
                    string key = owner == 0
                        ? local ? "online.host_you" : "online.host"
                        : local ? "online.player_you" : "online.player";
                    string role = LocalizedText.Table.Format(key, index + 1);
                    string selection = character == 0 ? LocalizedText.Table.Get("online.choose_character")
                        : LocalizedText.Table.Get(characters[character - 1].NameKey);
                    if (match.IsTeamRace)
                        roster[index].SetKey("online.team_seat",
                            LocalizedText.Table.Format("online.seat", role, selection),
                            LocalizedText.Table.Get(Modes.TeamRaceMode.TeamKeys[Modes.TeamRaceSeries.TeamOf(index)]));
                    else
                        roster[index].SetKey("online.seat", role, selection);
                }
                controls.Refresh(session.IsBusy);
            }

            if (!session.IsBusy && (viewChanged || wasBusy))
                App.Select(FirstSelected);
            wasBusy = session.IsBusy;
        }

        private static void PlaceRoom(RectTransform rect, float width, float height, float y) =>
            UiFactory.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(width, height), new Vector2(-340f, y));

        private static void Place(RectTransform rect, float width, float height, float verticalOffset)
        {
            UiFactory.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(width, height), new Vector2(0f, verticalOffset));
        }

        private static Button AddButton(Transform parent, string name, string key, ButtonStyle style, float y,
            UnityEngine.Events.UnityAction action)
        {
            var button = UiFactory.MakeButton(parent, name, key, style, new Vector2(Width, 90f), action, 42f);
            Place((RectTransform)button.transform, Width, 90f, y);
            return button;
        }
    }
}
