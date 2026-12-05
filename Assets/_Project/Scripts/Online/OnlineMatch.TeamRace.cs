using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Modes;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine.SceneManagement;

namespace GasSafari.Online
{
    // Sala de Carrera por Equipos online (M8-06): el anfitrión elige el modo, sortea las 3 pistas y cada jugador puede
    // cambiar de equipo. El reparto usa TeamRaceSeries, como el lobby local. Todo viaja en el mensaje de sala.
    internal sealed partial class OnlineMatch
    {
        public const byte ModeStory = 0;
        public const byte ModeTeamRace = 1;
        private const string TeamMessage = "gas.room.team";
        private readonly List<int> trackIndices = new List<int>();
        private readonly List<LevelData> teamTracks = new List<LevelData>();
        private readonly bool[] humans = new bool[GameSession.MAX_PLAYERS];
        private readonly List<int> blueSeats = new List<int>();
        private readonly List<int> orangeSeats = new List<int>();
        private byte roomMode;

        public byte RoomMode => roomMode;
        public bool IsTeamRace => roomMode == ModeTeamRace;
        public IReadOnlyList<LevelData> TeamTracks => teamTracks;

        private void PromoteRoundToTeam()
        {
            roomMode = ModeTeamRace;
            if (Services.IsReady)
                Services.Session.ModeId = Services.Session.RunMode = ProgressionRulesTeamRace;
            round.PromoteToTeam();
        }

        private void AttachTeamMessages() =>
            manager.CustomMessagingManager.RegisterNamedMessageHandler(TeamMessage, ReceiveTeamSwitch);

        private void DetachTeamMessages()
        {
            manager.CustomMessagingManager?.UnregisterNamedMessageHandler(TeamMessage);
            roomMode = ModeStory;
            trackIndices.Clear();
            teamTracks.Clear();
        }

        public void SelectMode(byte mode)
        {
            if (!IsHost || !IsInRoom || mode > ModeTeamRace || mode == roomMode)
                return;
            roomMode = mode;
            if (IsTeamRace)
            {
                TeamRaceSeries.AutoAssignSeats(Humans());
                if (trackIndices.Count == 0)
                    ShuffleTracks(false);
            }
            PublishRoom();
        }

        // 3 pistas compatibles al azar entre las que el anfitrión tiene abiertas y el build incluye.
        public void ShuffleTracks() => ShuffleTracks(true);

        private void ShuffleTracks(bool publish)
        {
            if (!IsHost || !IsInRoom)
                return;
            var data = Services.IsReady ? Services.Progression.Data : null;
            var available = TeamRaceSeries.AvailableTracks(catalog, data);
            available.RemoveAll(track => !levels.Contains(track));
            var picked = TeamRaceSeries.PickTracks(available, new System.Random(System.Environment.TickCount));
            SetTracks(picked);
            if (publish)
                PublishRoom();
        }

        private void SetTracks(IReadOnlyList<LevelData> tracks)
        {
            trackIndices.Clear();
            teamTracks.Clear();
            foreach (var track in tracks)
            {
                int index = levels.IndexOf(track);
                if (index < 0)
                    continue;
                trackIndices.Add(index);
                teamTracks.Add(track);
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Ensayo de dos instancias: fija las pistas de la serie.
        internal bool SetTrialTracks(IReadOnlyList<LevelData> tracks)
        {
            if (!IsHost || !IsInRoom || !IsTeamRace)
                return false;
            SetTracks(tracks);
            PublishRoom();
            return teamTracks.Count == tracks.Count;
        }

#endif
        public void SwitchTeam()
        {
            if (!IsInRoom || !IsTeamRace || LocalSeat < 0)
                return;
            if (IsHost)
            {
                ApplyTeamSwitch(manager.LocalClientId);
                return;
            }
            using var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            writer.WriteValueSafe((byte)0);
            manager.CustomMessagingManager.SendNamedMessage(TeamMessage, NetworkManager.ServerClientId, writer);
        }

        private void ReceiveTeamSwitch(ulong sender, FastBufferReader reader)
        {
            if (IsHost && IsInRoom && IsTeamRace)
                ApplyTeamSwitch(sender);
        }

        private void ApplyTeamSwitch(ulong owner)
        {
            if (TeamRaceSeries.TrySwitchSeat(Roster.SeatOf(owner), Humans()))
                PublishRoom();
        }

        // Quien entra a la sala va al equipo con menos jugadores.
        private void PlaceNewSeat(int seat)
        {
            if (!IsTeamRace || seat < 0)
                return;
            var current = Humans();
            int blue = 0, orange = 0;
            for (int i = 0; i < current.Length; i++)
            {
                if (i == seat || !current[i])
                    continue;
                if (TeamRaceSeries.TeamOf(i) == TeamRaceMode.BLUE)
                    blue++;
                else
                    orange++;
            }
            TeamRaceSeries.SetSeatTeam(seat, orange < blue ? TeamRaceMode.ORANGE : TeamRaceMode.BLUE);
        }

        private bool[] Humans()
        {
            for (int i = 0; i < humans.Length; i++)
                humans[i] = Roster.OwnerAt(i) != OnlineRoster.EmptyOwner;
            return humans;
        }

        private bool CanStartTeams => !IsTeamRace || teamTracks.Count > 0;

        // Antes de la primera pista: tripulaciones fijas para toda la serie y serie nueva.
        private LevelData BeginTeamSeries()
        {
            TeamRaceSeries.SplitSeats(Humans(), blueSeats, orangeSeats);
            TeamRaceSeries.Begin(teamTracks);
            return TeamRaceSeries.CurrentTrack;
        }

        // "Siguiente pista" del anfitrión; al terminar la serie todos vuelven a la sala.
        internal void NextTrack()
        {
            if (!IsHost || !IsPlaying || loadingScene != null || returning)
                return;
            var next = TeamRaceSeries.Advance();
            if (next == null)
            {
                ReturnToRoom();
                return;
            }
            if (networkScenes.LoadScene(next.sceneName, LoadSceneMode.Single) != SceneEventProgressStatus.Started)
                LoadFailed?.Invoke();
        }

        private void WriteTeamRoom(FastBufferWriter writer)
        {
            writer.WriteValueSafe(roomMode);
            for (int i = 0; i < GameSession.MAX_PLAYERS; i++)
                writer.WriteValueSafe((byte)TeamRaceSeries.TeamOf(i));
            writer.WriteValueSafe((byte)trackIndices.Count);
            foreach (int index in trackIndices)
                writer.WriteValueSafe((short)index);
        }

        private void ReadTeamRoom(FastBufferReader reader)
        {
            reader.ReadValueSafe(out roomMode);
            for (int i = 0; i < GameSession.MAX_PLAYERS; i++)
            {
                reader.ReadValueSafe(out byte team);
                TeamRaceSeries.SetSeatTeam(i, team);
            }
            reader.ReadValueSafe(out byte count);
            trackIndices.Clear();
            teamTracks.Clear();
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out short index);
                if (index < 0 || index >= levels.Count)
                    continue;
                trackIndices.Add(index);
                teamTracks.Add(levels[index]);
            }
        }
    }
}
