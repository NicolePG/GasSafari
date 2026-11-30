#if UNITY_EDITOR
using System.Collections;
using GasSafari.Input;
using GasSafari.Level;
using GasSafari.Online;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GasSafari.Tests
{
    public sealed class NetworkRaftTests
    {
        private const ushort Port = 7793;
        private const string PrefabPath = "Assets/_Project/Prefabs/Raft/NetworkRaft.prefab";

        private NetworkManager host;
        private NetworkManager guest;
        private WaterBaseLevel water;
        private bool wasRunningInBackground;

        private sealed class HeldCommand : IPlayerCommandSource
        {
            public PlayerCommand Current { get; } = new PlayerCommand { FartHeld = true, FartPresses = 1 };
        }

        [UnityTest]
        public IEnumerator HostSimulatesGuestFollowsAndReconnects()
        {
            wasRunningInBackground = Application.runInBackground;
            Application.runInBackground = true;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            water = new GameObject("NetworkTestWater").AddComponent<WaterBaseLevel>();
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
            if (guest != null) guest.Shutdown();
            if (host != null) host.Shutdown();
            yield return null;
            if (guest != null) Object.Destroy(guest.gameObject);
            if (host != null) Object.Destroy(host.gameObject);
            if (water != null) Object.Destroy(water.gameObject);
            Application.runInBackground = wasRunningInBackground;
            yield return null;
        }

        private static NetworkManager CreatePeer(string name, GameObject prefab)
        {
            var root = new GameObject(name);
            var transport = root.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", Port, "127.0.0.1");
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
