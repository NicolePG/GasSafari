using System.Collections.Generic;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Modes;
using Unity.Netcode;

namespace GasSafari.Online
{
    // Carrera por Equipos online (M8-06): la misma ronda de Historia con dos NetworkRaft. El anfitrión crea las dos balsas
    // en sus TeamRaceSpawn, reparte los cupos por equipo y simula todo (checkpoints, reapariciones, meta y serie en
    // TeamRaceMode). Cada instancia sigue con la cámara a la balsa de su equipo, sin pantalla dividida.
    internal sealed partial class OnlineStoryRound
    {
        private readonly List<NetworkCrew> replicaCrews = new List<NetworkCrew>();
        private readonly List<int> replicaWinners = new List<int>();
        private readonly List<float> replicaTimes = new List<float>();
        private readonly List<PlayerAvatar> blueAvatars = new List<PlayerAvatar>();
        private readonly List<PlayerAvatar> orangeAvatars = new List<PlayerAvatar>();
        private readonly List<int> blueNumbers = new List<int>();
        private readonly List<int> orangeNumbers = new List<int>();
        private TeamRaceMode teamMode;
        private NetworkRaft orangeRaft;
        private NetworkCrew orangeCrew;
        private PlayerSlot replicaPlayer;
        private int replicaRaceIndex = -1;

        internal TeamRaceMode TeamMode => teamMode;
        internal bool IsTeamRace => teamMode != null;

        // Invitado que entró por reconexión antes de recibir la sala: el anfitrión avisa en el estado que es por equipos.
        internal void PromoteToTeam()
        {
            if (teamMode != null || manager.IsServer)
                return;
            if (crew != null)
                crew.CrewChanged -= RefreshCrew;
            crew = null;
            raft = null;
            CreateTeamMode(returnToRoom, leave);
            foreach (var attached in replicaCrews)
                if (attached != null)
                    attached.BindReplicaInput(replicaPlayer?.CommandSource);
        }
        internal NetworkRaft OrangeRaft => orangeRaft;

        private void CreateTeamMode(System.Action returnToRoom, System.Action leave)
        {
            teamMode = TeamRaceMode.AttachOnline(level, !manager.IsServer);
            teamMode.CanAdvance = manager.IsServer;
            if (manager.IsServer)
            {
                teamMode.NextAction = match.NextTrack;
                teamMode.ExitAction = returnToRoom;
            }
            else
            {
                teamMode.NextAction = () => { };
                teamMode.ExitAction = leave;
            }
        }

        private void BeginTeams(byte[] lineup, OnlineRoster roster, PlayerSlot localPlayer)
        {
            TeamRaceMode.Lanes(out var bluePose, out var orangePose, out float lateral);
            level.Spawner.SetStartPose(bluePose.position, bluePose.rotation);
            raft = level.Spawner.PrepareOnlineRaft(prefab);
            orangeRaft = level.Spawner.PrepareOnlineRaft(prefab, orangePose.position, orangePose.rotation);
            level.Spawner.SetOnlineRaft(raft);
            if (checkpoints != null)
                checkpoints.RaftRespawned += OnRaftRespawned;
            raft.NetworkObject.Spawn(destroyWithScene: true);
            orangeRaft.NetworkObject.Spawn(destroyWithScene: true);
            crew = raft.GetComponent<NetworkCrew>();
            orangeCrew = orangeRaft.GetComponent<NetworkCrew>();

            int localSeat = roster.SeatOf(manager.LocalClientId);
            int viewTeam = TeamRaceSeries.TeamOf(localSeat);
            for (int seat = 0; seat < lineup.Length; seat++)
            {
                bool orange = TeamRaceSeries.TeamOf(seat) == TeamRaceMode.ORANGE;
                var target = orange ? orangeRaft : raft;
                var targetCrew = orange ? orangeCrew : crew;
                ulong owner = roster.OwnerAt(seat);
                if (owner == OnlineRoster.EmptyOwner)
                    owner = OnlineRoster.BotOwner;
                var source = owner == manager.LocalClientId ? localPlayer?.CommandSource :
                    target.Commands.GetRemoteSource(owner);
                targetCrew.AssignMatchSeat(seat, owner, lineup[seat], source);
            }
            (viewTeam == TeamRaceMode.ORANGE ? orangeCrew : crew).BindRumble(level.Spawner.Rumble, localPlayer);

            CollectCrews();
            teamMode.BindOnline(raft.Raft, orangeRaft.Raft, orangeAvatars, viewTeam, bluePose, orangePose, lateral);
            BindTeamPresentation(viewTeam);
            level.BeginPrepared();
        }

        // Invitado: las dos tripulaciones llegan por separado; se atan cuando el anfitrión dice cuál es cuál.
        private void AttachTeamReplica(NetworkCrew networkCrew, PlayerSlot localPlayer) =>
            networkCrew.BindReplicaInput(localPlayer?.CommandSource);

        private void BindReplicaTeams(ulong blueId, ulong orangeId)
        {
            NetworkCrew blue = null, orange = null;
            foreach (var candidate in replicaCrews)
            {
                if (candidate == null || !candidate.IsSpawned)
                    continue;
                if (candidate.NetworkObjectId == blueId)
                    blue = candidate;
                else if (candidate.NetworkObjectId == orangeId)
                    orange = candidate;
            }
            if (blue == null || orange == null)
                return;

            crew = blue;
            orangeCrew = orange;
            raft = blue.GetComponent<NetworkRaft>();
            orangeRaft = orange.GetComponent<NetworkRaft>();
            int viewTeam = LocalTeam();
            CollectCrews();
            teamMode.BindOnline(raft.Raft, orangeRaft.Raft, null, viewTeam, default, default, 0f);
            BindTeamPresentation(viewTeam);
            if (Services.Music != null)
                Services.Music.PlayLevel(level.Data.musicId, level.Data.isBoss);
        }

        // Equipo del invitado: la balsa donde está su cupo; si la tripulación todavía no lo muestra, el reparto de la sala.
        private int LocalTeam()
        {
            if (orangeCrew != null && orangeCrew.LocalSeat >= 0)
                return TeamRaceMode.ORANGE;
            if (crew != null && crew.LocalSeat >= 0)
                return TeamRaceMode.BLUE;
            return TeamRaceSeries.TeamOf(match != null ? match.LocalSeat : -1);
        }

        private void BindTeamPresentation(int viewTeam)
        {
            level.Spawner.SetOnlineRaft(raft);
            level.Spawner.SetOnlineCrew(crew);
            BindView(viewTeam);
            hud?.Bind(level);
            crew.CrewChanged += RefreshCrew;
            orangeCrew.CrewChanged += RefreshCrew;
            ShowTeamCrews();
        }

        private void BindView(int viewTeam)
        {
            cameraRig?.Bind(viewTeam == TeamRaceMode.ORANGE ? orangeRaft.Raft : raft.Raft);
            if (!manager.IsServer)
                (viewTeam == TeamRaceMode.ORANGE ? orangeCrew : crew).BindRumble(level.Spawner.Rumble, replicaPlayer);
            teamMode.SetViewTeam(viewTeam);
        }

        private void CollectCrews()
        {
            Collect(crew, blueAvatars, blueNumbers);
            Collect(orangeCrew, orangeAvatars, orangeNumbers);
        }

        private static void Collect(NetworkCrew source, List<PlayerAvatar> avatars, List<int> numbers)
        {
            avatars.Clear();
            numbers.Clear();
            for (int seat = 0; seat < GameSession.MAX_PLAYERS; seat++)
            {
                var avatar = source.GetAvatar(seat);
                if (avatar == null)
                    continue;
                avatars.Add(avatar);
                numbers.Add(seat + 1);
            }
        }

        private void ShowTeamCrews()
        {
            if (crew == null || orangeCrew == null)
                return;
            level.Spawner.SetOnlineCrew(crew);
            CollectCrews();
            teamMode.ShowCrews(blueAvatars, blueNumbers, orangeAvatars, orangeNumbers);
            // Al recuperar su cupo, el invitado puede descubrir recién ahí en qué balsa está.
            if (!manager.IsServer && LocalTeam() != teamMode.ViewTeam)
                BindView(LocalTeam());
        }

        private void WriteTeam(ref FastBufferWriter writer)
        {
            writer.WriteValueSafe(raft != null ? raft.NetworkObjectId : 0UL);
            writer.WriteValueSafe(orangeRaft != null ? orangeRaft.NetworkObjectId : 0UL);
            writer.WriteValueSafe((sbyte)teamMode.Winner);
            writer.WriteValueSafe(teamMode.WinnerTime);
            writer.WriteValueSafe((byte)TeamRaceSeries.RaceIndex);
            var winners = TeamRaceSeries.Winners;
            var times = TeamRaceSeries.Times;
            writer.WriteValueSafe((byte)winners.Count);
            for (int i = 0; i < winners.Count; i++)
            {
                writer.WriteValueSafe((byte)winners[i]);
                writer.WriteValueSafe(times[i]);
            }
        }

        private void ReadTeam(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong blueId);
            reader.ReadValueSafe(out ulong orangeId);
            reader.ReadValueSafe(out sbyte winner);
            reader.ReadValueSafe(out float winnerTime);
            reader.ReadValueSafe(out byte raceIndex);
            reader.ReadValueSafe(out byte count);
            var tracks = match != null ? match.TeamTracks : null;
            bool changed = raceIndex != replicaRaceIndex || count != replicaWinners.Count ||
                (tracks != null && tracks.Count != TeamRaceSeries.Tracks.Count);
            if (changed)
            {
                replicaWinners.Clear();
                replicaTimes.Clear();
            }
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out byte team);
                reader.ReadValueSafe(out float time);
                if (changed)
                {
                    replicaWinners.Add(team);
                    replicaTimes.Add(time);
                }
            }
            if (changed)
            {
                replicaRaceIndex = raceIndex;
                TeamRaceSeries.ApplySnapshot(tracks, raceIndex, replicaWinners, replicaTimes);
            }
            if (orangeRaft == null && blueId != 0UL)
                BindReplicaTeams(blueId, orangeId);
            if (HasRaft)
                teamMode.ApplyOnlineWinner(winner, winnerTime);
        }
    }
}
