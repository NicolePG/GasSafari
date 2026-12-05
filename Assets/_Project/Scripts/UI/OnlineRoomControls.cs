using System;
using GasSafari.Characters;
using GasSafari.Online;
using GasSafari.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace GasSafari.UI
{
    internal sealed class OnlineRoomControls
    {
        private readonly LobbyScreen lobby;
        private readonly LobbyScreen.Column preview;
        private readonly Func<OnlineMatch> getMatch;
        private readonly CharacterData[] characters;
        private readonly Button previous;
        private readonly Button next;
        private readonly Button choose;
        private readonly Button previousLevel;
        private readonly Button nextLevel;
        private readonly Button start;
        private readonly LocalizedText level;
        private readonly LocalizedText mode;
        private readonly Button previousMode;
        private readonly Button nextMode;
        private readonly Button switchTeam;
        private readonly Button shuffle;
        private CharacterData candidate;
        private readonly LocalizedText chooseLabel;

        public OnlineRoomControls(LobbyScreen lobby, RectTransform root, Func<OnlineMatch> getMatch)
        {
            this.lobby = lobby;
            this.getMatch = getMatch;
            characters = GameCatalog.Instance.characters;
            preview = lobby.BuildOnlinePreview(root);
            Place((RectTransform)preview.Root.transform, 450f, 740f, 365f, 0f);
            previous = Make(root, "PreviousCharacter", "online.previous", 72f, 184f, -273f, () => Cycle(-1));
            next = Make(root, "NextCharacter", "online.next", 72f, 546f, -273f, () => Cycle(1));
            choose = Make(root, "ChooseCharacter", "online.confirm_character", 276f, 365f, -273f, Choose);
            chooseLabel = choose.GetComponentInChildren<LocalizedText>();
            // El anfitrión elige Historia o Carrera por Equipos (M8-06).
            mode = UiFactory.Label(root, "Mode", null, 34f, color: UiFactory.Gold).Outlined();
            Place(mode.Label.rectTransform, 560f, 50f, -340f, -134f);
            previousMode = Make(root, "PreviousMode", "online.previous", 68f, -675f, -134f, () => ToggleMode());
            nextMode = Make(root, "NextMode", "online.next", 68f, -5f, -134f, () => ToggleMode());
            switchTeam = Make(root, "SwitchTeam", "online.switch_team", 275f, -480f, -370f, () => getMatch().SwitchTeam());
            shuffle = Make(root, "ShuffleTracks", "teamrace.lobby.shuffle", 275f, -200f, -370f, () => getMatch().ShuffleTracks());
            level = UiFactory.Label(root, "Level", null, 34f).Outlined();
            Place(level.Label.rectTransform, 560f, 56f, -340f, -185f);
            previousLevel = Make(root, "PreviousLevel", "online.previous", 68f, -675f, -185f, () => CycleLevel(-1));
            nextLevel = Make(root, "NextLevel", "online.next", 68f, -5f, -185f, () => CycleLevel(1));
            start = Make(root, "Start", "online.start", 570f, -340f, -237f, () => getMatch().StartLevel());
        }

        public void Reset() => candidate = null;

        public void Refresh(bool busy)
        {
            var match = getMatch();
            bool host = match.IsHost;
            bool canEdit = match.IsInRoom && !busy;
            int seat = match.LocalSeat;
            byte selected = seat >= 0 ? match.Roster.CharacterAt(seat) : (byte)0;
            if (candidate == null || IsTaken(candidate))
                candidate = selected > 0 ? characters[selected - 1] :
                    LobbyScreen.NextCharacter(characters, null, 1, IsTaken);

            lobby.ShowOnlinePreview(preview, candidate, Mathf.Max(0, seat));
            bool canChoose = canEdit && seat >= 0;
            previous.interactable = next.interactable = canChoose;
            bool confirmed = selected > 0 && candidate == characters[selected - 1];
            chooseLabel.SetKey(confirmed ? "ui.ready" : "online.confirm_character");
            choose.interactable = canChoose && candidate != null && !confirmed;
            bool teams = match.IsTeamRace;
            mode.SetKey("online.mode", LocalizedText.Table.Get(teams ? "mode.teamrace.name" : "mode.story.name"));
            previousMode.gameObject.SetActive(host);
            nextMode.gameObject.SetActive(host);
            previousMode.interactable = nextMode.interactable = canEdit;
            switchTeam.gameObject.SetActive(teams);
            switchTeam.interactable = canEdit && seat >= 0;
            shuffle.gameObject.SetActive(teams && host);
            shuffle.interactable = canEdit;
            previousLevel.gameObject.SetActive(host && !teams);
            nextLevel.gameObject.SetActive(host && !teams);
            start.gameObject.SetActive(host);
            previousLevel.interactable = nextLevel.interactable = canEdit && match.Levels.Count > 1;
            start.interactable = canEdit && match.CanStart;
            if (teams)
                level.SetKey("online.tracks", TrackList(match));
            else if (match.LevelIndex >= 0 && match.LevelIndex < match.Levels.Count)
            {
                var selectedLevel = match.Levels[match.LevelIndex];
                level.SetKey("online.level", selectedLevel.id, LocalizedText.Table.Get(selectedLevel.NameKey));
            }
        }

        private static string TrackList(OnlineMatch match)
        {
            var tracks = match.TeamTracks;
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < tracks.Count; i++)
            {
                if (i > 0)
                    text.Append(" · ");
                text.Append(tracks[i].id);
            }
            return text.ToString();
        }

        private void ToggleMode()
        {
            var match = getMatch();
            match.SelectMode(match.IsTeamRace ? OnlineMatch.ModeStory : OnlineMatch.ModeTeamRace);
        }

        private bool IsTaken(CharacterData character)
        {
            var match = getMatch();
            int index = Array.IndexOf(characters, character) + 1;
            for (int i = 0; i < LobbyScreen.COLUMNS; i++)
                if (i != match.LocalSeat && match.Roster.CharacterAt(i) == index)
                    return true;
            return false;
        }

        private void Cycle(int step)
        {
            candidate = LobbyScreen.NextCharacter(characters, candidate, step, IsTaken);
            Refresh(false);
        }

        private void Choose()
        {
            int index = Array.IndexOf(characters, candidate);
            if (index >= 0)
                getMatch().SelectCharacter((byte)(index + 1));
        }

        private void CycleLevel(int step)
        {
            var match = getMatch();
            int count = match.Levels.Count;
            if (count > 0)
                match.SelectLevel((match.LevelIndex + step + count) % count);
        }

        private static Button Make(Transform parent, string name, string key, float width, float x, float y,
            UnityEngine.Events.UnityAction callback)
        {
            var button = UiFactory.MakeButton(parent, name, key, ButtonStyle.Blue, new Vector2(width, 60f), callback, 32f);
            Place((RectTransform)button.transform, width, 60f, x, y);
            return button;
        }

        private static void Place(RectTransform rect, float width, float height, float x, float y) =>
            UiFactory.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(width, height), new Vector2(x, y));
    }
}
