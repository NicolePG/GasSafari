#if UNITY_EDITOR
using System;
using System.Collections;
using GasSafari.Abilities;
using GasSafari.Bots;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Level;
using GasSafari.Online;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Team;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GasSafari.Tests
{
    public sealed class NetworkRaftTests
    {
        private const ushort Port = 7793;
        private const string PrefabPath = "Assets/_Project/Prefabs/Raft/NetworkRaft.prefab";
        private static readonly int[] SimulatedDelays = { 0, 25, 75, 150 };
        public static readonly bool[] SolidBank = { false, true };

        private NetworkManager host;
        private NetworkManager guest;
        private WaterBaseLevel water;
        private bool wasRunningInBackground;

        private sealed class HeldCommand : IPlayerCommandSource
        {
            public PlayerCommand Current { get; } = new PlayerCommand { FartHeld = true, FartPresses = 1 };
        }

        private sealed class MutableCommand : IPlayerCommandSource
        {
            public PlayerCommand Command;
            public PlayerCommand Current => Command;
        }

        [UnityTest]
        public IEnumerator HostAbilityCannotLeaveWaterOrCrossWall([ValueSource(nameof(SolidBank))] bool wall)
        {
            wasRunningInBackground = Application.runInBackground;
            PrepareWater();
            var surface = GameObject.CreatePrimitive(PrimitiveType.Plane);
            surface.transform.SetParent(water.transform);
            surface.layer = GameLayers.Water;
            surface.transform.position = Vector3.back * 20f;
            surface.transform.localScale = new Vector3(12f, 1f, 4f);
            if (wall)
            {
                var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
                barrier.layer = GameLayers.Environment;
                barrier.transform.SetParent(water.transform);
                barrier.transform.position = Vector3.up;
                barrier.transform.localScale = new Vector3(20f, 4f, 0.3f);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            host = CreatePeer("Host", prefab, Port + 400);
            Assert.IsTrue(host.StartHost());
            var crew = Object.Instantiate(prefab, new Vector3(0f, 0.6f, -4f), Quaternion.identity).GetComponent<NetworkCrew>();
            crew.NetworkObject.Spawn();
            var raft = crew.GetComponent<RaftController>();
            var source = new MutableCommand();
            Assert.IsTrue(crew.RequestSeat(GameCatalog.Instance.FindCharacter("Marty"), source));
            yield return Until(() => crew.GetAvatar(0) != null, "Marty se sienta en el anfitrión");
            Assert.IsFalse(raft.Body.isKinematic);

            raft.Body.velocity = Vector3.forward * raft.Balance.maxWaterSpeed;
            source.Command.AbilityPresses++;
            var runner = crew.GetAvatar(0).GetComponent<AbilityRunner>();
            yield return Until(() => !runner.Cooldown.IsReady, "el anfitrión aplica el Galope Turbo");
            for (int i = 0; i < 32; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.Less(raft.Body.position.z, wall ? -0.15f : 0f);
            }
        }

        [UnityTest]
        public IEnumerator CrewReplicatesAuthorityAndKeepsDisconnectedSeatEmpty(
            [ValueSource(nameof(SimulatedDelays))] int packetDelay)
        {
            wasRunningInBackground = Application.runInBackground;
            Application.runInBackground = true;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            PrepareWater();
            ushort port = (ushort)(Port + packetDelay + 1);
            host = CreatePeer("Host", prefab, port);
            Assert.That(host.StartHost(), Is.True);
            var authority = Object.Instantiate(prefab, Vector3.up * 0.35f, Quaternion.identity).GetComponent<NetworkCrew>();
            authority.NetworkObject.Spawn();
            var catalog = GameCatalog.Instance;
            var local = new MutableCommand();
            var remote = new MutableCommand();
            var alex = catalog.FindCharacter("Alex");
            var marty = catalog.FindCharacter("Marty");
            Assert.That(authority.RequestSeat(alex, local), Is.True);

            guest = CreatePeer("Guest", prefab, port);
            guest.GetComponent<UnityTransport>().SetDebugSimulatorParameters(packetDelay, 0, packetDelay > 0 ? 2 : 0);
            Assert.That(guest.StartClient(), Is.True);
            yield return WaitForReplica(authority.NetworkObjectId);
            var replica = Replica(authority.NetworkObjectId).GetComponent<NetworkCrew>();
            Assert.That(replica.GetAvatar(0).Character, Is.SameAs(alex));
            Assert.That(replica.RequestSeat(alex, remote), Is.True);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(replica.LocalSeat, Is.EqualTo(-1));
            Assert.That(replica.RequestSeat(marty, remote), Is.True);
            yield return Until(() => replica.LocalSeat == 1, "el invitado recibe su asiento");
            var ownAvatar = replica.GetAvatar(1);
            var simulated = authority.GetAvatar(1);
            Assert.That(ownAvatar.Character, Is.SameAs(marty));
            Assert.That(ownAvatar.GetComponent<Rigidbody>().isKinematic, Is.True);
            Assert.That(ownAvatar.GetComponent<Rigidbody>().detectCollisions, Is.False);
            Assert.That(ownAvatar.GetComponent<AbilityRunner>().enabled, Is.False);

            var avatarSeat = ownAvatar.GetComponent<PlayerSeat>();
            float initialAngle = avatarSeat.Angle;
            remote.Command.SeatMove = -1f;
            remote.Command.Aim = 0.75f;
            yield return Until(() => Mathf.Abs(Mathf.DeltaAngle(initialAngle, avatarSeat.Angle)) > 5f &&
                Mathf.Abs(avatarSeat.AimOffset) > 20f, "posición y puntería del invitado");
            remote.Command.SeatMove = 0f;
            remote.Command.GrabHeld = true;
            var state = ownAvatar.GetComponent<AvatarStateMachine>();
            yield return Until(() => state.IsGrabbing, "agarre replicado");
            remote.Command.GrabHeld = false;
            yield return Until(() => !state.IsGrabbing, "soltar el agarre");

            int puffs = 0;
            ownAvatar.GetComponent<FartThruster>().Farted += (type, _, __) => { if (type == FartType.Puff) puffs++; };
            remote.Command.FartPresses++;
            yield return Until(() => puffs == 1 && ownAvatar.Gas.Normalized < 0.98f, "toque y gasto de gas");
            Assert.That(ownAvatar.Gas.Normalized, Is.EqualTo(simulated.Gas.Normalized).Within(0.01f));

            int abilities = 0;
            simulated.GetComponent<AbilityRunner>().Activated += _ => abilities++;
            remote.Command.AbilityPresses++;
            yield return Until(() => abilities == 1, "habilidad del invitado ejecutada por el anfitrión");

            var meter = authority.GetComponent<TeamMeter>();
            float hostPower = -1f;
            float guestPower = -1f;
            authority.SuperFartPlayed += value => hostPower = value;
            replica.SuperFartPlayed += value => guestPower = value;
            meter.Set(meter.Max);
            yield return Until(() => replica.TeamCharge == 1f, "medidor listo en el invitado");
            remote.Command.SuperHeld = local.Command.SuperHeld = true;
            yield return Until(() => guestPower >= 0f, "evento Súper Pedo del invitado");
            Assert.That(hostPower, Is.EqualTo(1f));
            Assert.That(guestPower, Is.EqualTo(1f));
            yield return Until(() => replica.TeamCharge == 0f, "medidor gastado en el invitado");

            var gloria = catalog.FindCharacter("Gloria");
            Assert.That(replica.AddBot(gloria), Is.False);
            Assert.That(authority.AddBot(gloria), Is.True);
            yield return Until(() => replica.GetAvatar(2) != null, "avatar del bot replicado");
            Assert.That(authority.GetAvatar(2).GetComponent<BotBrain>(), Is.Not.Null);
            Assert.That(replica.GetAvatar(2).GetComponent<BotBrain>(), Is.Null);

            if (packetDelay == 0)
                guest.Shutdown();
            else
                host.DisconnectClient(guest.LocalClientId);
            yield return Until(() => authority.GetAvatar(1) == null && !guest.IsListening && !guest.ShutdownInProgress,
                "cupo desconectado libre");
            var seats = authority.GetComponent<RaftSeats>();
            Assert.That(seats.Crew.Count, Is.EqualTo(2));
            Object.Destroy(guest.gameObject);
            yield return null;
            guest = CreatePeer("ReturningGuest", prefab, port);
            Assert.That(guest.StartClient(), Is.True);
            yield return WaitForReplica(authority.NetworkObjectId);
            var reconnected = Replica(authority.NetworkObjectId).GetComponent<NetworkCrew>();
            Assert.That(reconnected.GetAvatar(1), Is.Null);
            Assert.That(reconnected.RequestSeat(marty, remote), Is.True);
            yield return Until(() => reconnected.LocalSeat == 1, "el invitado puede volver a escoger el cupo");
        }

        private static IEnumerator Until(Func<bool> predicate, string description)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 5d;
            while (!predicate() && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(predicate(), Is.True, description);
        }

        // M9-06: se ejecuta solo a mano. Usa UDP directo en loopback (127.0.0.1). En Windows, al cerrar el invitado, el siguiente
        // envío del anfitrión a ese puerto devuelve un ICMP de puerto inalcanzable. La recepción del socket falla (WSAECONNRESET),
        // y Unity Transport registra el error "All socket receive requests were marked as failed" y recrea el socket. Ese error
        // hace fallar la prueba aunque la reconexión termine bien. El juego no usa UDP directo: las salas van por Relay, donde
        // el anfitrión solo habla con el servidor de Relay, y su reconexión se verifica en OnlineReconnectWindowsTests.
        [UnityTest, Explicit("UDP directo en loopback: en Windows, Unity Transport registra un error al recrear el socket tras " +
            "el ICMP de puerto cerrado del invitado. Producción usa Relay (M9-06).")]
        public IEnumerator HostSimulatesGuestFollowsAndReconnects()
        {
            wasRunningInBackground = Application.runInBackground;
            Application.runInBackground = true;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            PrepareWater();
            host = CreatePeer("Host", prefab);
            Assert.That(host.StartHost(), Is.True);
            var authority = Object.Instantiate(prefab, Vector3.up * 0.35f, Quaternion.identity).GetComponent<NetworkRaft>();
            authority.NetworkObject.Spawn();

            guest = CreatePeer("Guest", prefab);
            Assert.That(guest.StartClient(), Is.True);
            yield return WaitForReplica(authority.NetworkObjectId);
            var replica = Replica(authority.NetworkObjectId);
            Assert.That(authority.Raft.Body.isKinematic, Is.False);
            Assert.That(replica.Raft.Body.isKinematic, Is.True);
            Assert.That(replica.Raft.Buoyancy.enabled, Is.False);
            Assert.That(replica.Raft.Body.detectCollisions, Is.False);
            Assert.That(replica.Chambers.PopChamber(0), Is.False);

            replica.Commands.SetLocalSource(new HeldCommand());
            ulong guestId = guest.LocalClientId;
            var command = authority.Commands.GetRemoteSource(guestId);
            var deadline = Time.realtimeSinceStartupAsDouble + 5d;
            while (!command.Current.FartHeld && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(command.Current.FartHeld, Is.True);
            Assert.That(command.Current.FartPresses, Is.EqualTo(1));

            Vector3 startingPosition = authority.transform.position;
            float maxDistance = 0f;
            float maxTravel = 0f;
            float maxRotationError = 0f;
            float maxGuestSpeed = 0f;
            int samples = 0;
            double startedAt = Time.realtimeSinceStartupAsDouble;
            do
            {
                yield return new WaitForFixedUpdate();
                float angle = (float)(Time.realtimeSinceStartupAsDouble - startedAt) * 0.6f;
                var thrust = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3f;
                Vector3 point = authority.Raft.Body.worldCenterOfMass + Vector3.right * 0.4f;
                if (command.Current.FartHeld)
                    authority.Raft.ApplyThrust(thrust, point, ForceMode.Acceleration);
                yield return null;
                Assert.That(guest.IsConnectedClient, Is.True);
                maxDistance = Mathf.Max(maxDistance, Vector3.Distance(authority.transform.position, replica.transform.position));
                maxTravel = Mathf.Max(maxTravel, Vector3.Distance(startingPosition, replica.transform.position));
                maxRotationError = Mathf.Max(maxRotationError, Quaternion.Angle(authority.transform.rotation, replica.transform.rotation));
                maxGuestSpeed = Mathf.Max(maxGuestSpeed, replica.Velocity.magnitude);
                samples++;
            } while (Time.realtimeSinceStartupAsDouble - startedAt < 60d);

            Debug.Log(System.FormattableString.Invariant(
                $"M8-02 UDP local · {Time.realtimeSinceStartupAsDouble - startedAt:F2} s · {samples} muestras · posición máx. {maxDistance:F3} m · rotación máx. {maxRotationError:F2}° · desplazamiento {maxTravel:F2} m · velocidad máx. invitado {maxGuestSpeed:F2} m/s"));
            Assert.That(maxTravel, Is.GreaterThan(2f));
            Assert.That(maxGuestSpeed, Is.GreaterThan(0.5f));
            Assert.That(maxDistance, Is.LessThan(1f));

            authority.Chambers.PopChamber(0);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(replica.Chambers.IntactMask, Is.EqualTo(14));
            for (int i = 1; i < 4; i++)
                authority.Chambers.PopChamber(i);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(replica.Chambers.IsSinking, Is.True);
            guest.Shutdown();
            deadline = Time.realtimeSinceStartupAsDouble + 5d;
            while ((guest.IsListening || authority.Commands.GetRemoteSource(guestId) != null) &&
                   Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(authority.Commands.GetRemoteSource(guestId), Is.Null);
            Assert.That(command.Current.FartHeld, Is.False);
            Assert.That(host.IsListening, Is.True);

            guest.GetComponent<UnityTransport>().SetDebugSimulatorParameters(75, 0, 2);
            Assert.That(guest.StartClient(), Is.True);
            yield return WaitForReplica(authority.NetworkObjectId);
            replica = Replica(authority.NetworkObjectId);
            Assert.That(guest.LocalClientId, Is.Not.EqualTo(guestId));
            Assert.That(replica.Chambers.IsSinking, Is.True);
            Assert.That(replica.Chambers.IntactMask, Is.Zero);
            authority.Chambers.SetState(15);
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(replica.Chambers.IsSinking, Is.False);
            Assert.That(replica.Chambers.IntactMask, Is.EqualTo(15));
        }

        [UnityTearDown]
        public IEnumerator StopPeers()
        {
            if (host != null && guest != null && host.IsListening && guest.IsConnectedClient)
            {
                host.DisconnectClient(guest.LocalClientId);
                double deadline = Time.realtimeSinceStartupAsDouble + 1d;
                while (guest.IsListening && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
            }
            if (guest != null && guest.IsListening) guest.Shutdown();
            if (host != null) host.Shutdown();
            yield return null;
            if (guest != null) Object.Destroy(guest.gameObject);
            if (host != null) Object.Destroy(host.gameObject);
            if (water != null) Object.Destroy(water.gameObject);
            Application.runInBackground = wasRunningInBackground;
            yield return null;
        }

        private void PrepareWater()
        {
            water = new GameObject("NetworkTestWater").AddComponent<WaterBaseLevel>();
            if (Object.FindFirstObjectByType<AudioListener>() == null)
                water.gameObject.AddComponent<AudioListener>();
        }

        private static NetworkManager CreatePeer(string name, GameObject prefab, ushort port = Port)
        {
            var root = new GameObject(name);
            var transport = root.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", port, "127.0.0.1");
            var peer = root.AddComponent<NetworkManager>();
            peer.NetworkConfig = new NetworkConfig { NetworkTransport = transport, EnableSceneManagement = false, TickRate = 30 };
            peer.AddNetworkPrefab(prefab);
            return peer;
        }

        private NetworkRaft Replica(ulong id) => guest.SpawnManager != null &&
            guest.SpawnManager.SpawnedObjects.TryGetValue(id, out var replica) ? replica.GetComponent<NetworkRaft>() : null;

        private IEnumerator WaitForReplica(ulong id)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 10d;
            while ((!guest.IsConnectedClient || Replica(id) == null) && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(guest.IsConnectedClient, Is.True);
            Assert.That(Replica(id), Is.Not.Null);
        }
    }
}
#endif
