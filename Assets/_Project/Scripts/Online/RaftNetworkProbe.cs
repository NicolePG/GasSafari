using System;
using GasSafari.Input;
using GasSafari.Level;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace GasSafari.Online
{
    public sealed class RaftNetworkProbe : MonoBehaviour, IPlayerCommandSource
    {
        private const ushort Port = 7792;
        private const float TestDuration = 65f;
        private const float ReconnectDelay = 3f;

        [SerializeField] private GameObject raftPrefab;
        [SerializeField] private int packetDelayMs;
        [SerializeField] private int packetLossPercent;
        [SerializeField] private bool avatarMode = true;
        [SerializeField] private bool automaticAvatarTrial;

        private NetworkManager manager;
        private NetworkRaft networkRaft;
        private RemoteCommandSource remote;
        private RaftProbeCapture capture;
        private RaftAvatarProbe avatarProbe;
        private bool host;
        private bool autoReconnect = true;
        private bool reconnected;
        private bool drive;
        private bool previousFart;
        private bool initialTestsDone;
        private float connectedAt;
        private float nextJoinAt;
        private int chamberAction;
        private int connectionNumber;
        private byte fartPresses;

        public PlayerCommand Current { get; private set; }

        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            host = Application.isEditor || Array.IndexOf(args, "-raftHost") >= 0;
            drive = host;
            Application.runInBackground = true;
            var transport = gameObject.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", Port, "127.0.0.1");
            transport.SetDebugSimulatorParameters(packetDelayMs, 0, packetLossPercent);
            manager = gameObject.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,
                TickRate = 30
            };
            manager.AddNetworkPrefab(raftPrefab);
            gameObject.AddComponent<WaterBaseLevel>();
            if (avatarMode && Array.IndexOf(args, "-raftOnly") < 0)
            {
                avatarProbe = gameObject.AddComponent<RaftAvatarProbe>();
                avatarProbe.Configure(host, automaticAvatarTrial || Array.IndexOf(args, "-avatarTrial") >= 0);
            }
            else
                capture = new RaftProbeCapture(host);
        }

        private void OnEnable()
        {
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
        }

        private void OnDisable()
        {
            manager.OnClientConnectedCallback -= OnConnected;
            manager.OnClientDisconnectCallback -= OnDisconnected;
            capture?.Dispose();
        }

        private void Start()
        {
            if (!host || !manager.StartHost())
                return;
            networkRaft = Instantiate(raftPrefab, new Vector3(0f, 0.35f, 0f), Quaternion.identity)
                .GetComponent<NetworkRaft>();
            networkRaft.NetworkObject.Spawn();
            avatarProbe?.Attach(networkRaft);
        }

        private void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (!host && autoReconnect && !manager.IsListening && !manager.ShutdownInProgress && now >= nextJoinAt)
            {
                nextJoinAt = now + ReconnectDelay;
                manager.StartClient();
            }

            if (networkRaft == null && manager.IsConnectedClient)
            {
                // With scene synchronization off, NGO may deliver the raft after the connection callback.
                foreach (var spawned in manager.SpawnManager.SpawnedObjectsList)
                {
                    if (!spawned.TryGetComponent(out networkRaft))
                        continue;
                    if (avatarProbe == null)
                        networkRaft.Commands.SetLocalSource(this);
                    else
                        avatarProbe.Attach(networkRaft);
                    break;
                }
            }

            if (networkRaft == null || avatarProbe != null)
                return;
            float elapsed = now - connectedAt;
            bool automaticGuestBurst = !host && connectionNumber == 1 && elapsed >= 12f && elapsed < 24f;
            bool fart = drive || automaticGuestBurst;
            if (fart && !previousFart)
                fartPresses++;
            previousFart = fart;
            Current = new PlayerCommand { FartHeld = fart, FartPresses = fartPresses, Aim = Mathf.Sin(now * 0.6f) };

            if (!host && manager.IsConnectedClient && autoReconnect && !reconnected && elapsed >= TestDuration)
            {
                reconnected = true;
                DisconnectGuest();
            }
        }

        private void FixedUpdate()
        {
            if (!host || networkRaft == null || avatarProbe != null)
                return;

            var raft = networkRaft.Raft;
            double phase = Time.fixedTimeAsDouble * 0.45;
            var direction = new Vector3((float)Math.Cos(phase), 0f, (float)Math.Sin(phase));
            ApplyProbeThrust(raft, Current, direction);
            if (remote != null)
                ApplyProbeThrust(raft, remote.Current, Vector3.Cross(Vector3.up, direction));

            switch (chamberAction)
            {
                case 1: networkRaft.Chambers.PopChamber(0); break;
                case 2: networkRaft.Chambers.SetState(15); break;
                case 3:
                    for (int i = 0; i < Raft.RaftChambers.CHAMBER_COUNT; i++)
                        networkRaft.Chambers.PopChamber(i);
                    break;
            }
            chamberAction = 0;
        }

        private static void ApplyProbeThrust(Raft.RaftController raft, PlayerCommand command, Vector3 direction)
        {
            if (!command.FartHeld)
                return;
            Vector3 offset = Vector3.Cross(Vector3.up, direction) * command.Aim * 0.45f;
            raft.ApplyThrust(direction * 4f, raft.Body.worldCenterOfMass + offset, ForceMode.Acceleration);
        }

        private void LateUpdate()
        {
            if (avatarProbe != null || networkRaft == null || connectionNumber == 0 || !manager.IsConnectedClient)
                return;
            if (host && connectionNumber == 1 && !initialTestsDone)
            {
                float elapsed = Time.realtimeSinceStartup - connectedAt;
                if (elapsed >= 36f)
                {
                    chamberAction = 2;
                    initialTestsDone = true;
                }
                else if (elapsed >= 34f && !networkRaft.Chambers.IsSinking)
                    chamberAction = 3;
                else if (elapsed >= 28f && elapsed < 34f && networkRaft.Chambers.IsIntact(0))
                    chamberAction = 1;
            }
            capture.Sample(connectionNumber, networkRaft, remote?.Current.FartHeld ?? false);
        }

        private void OnConnected(ulong clientId)
        {
            if (host && clientId == NetworkManager.ServerClientId)
                return;
            if (host && avatarProbe == null)
                remote = networkRaft.Commands.GetRemoteSource(clientId);
            connectedAt = Time.realtimeSinceStartup;
            connectionNumber++;
        }

        private void OnDisconnected(ulong clientId)
        {
            if (host)
                remote = null;
            else
                networkRaft = null;
            capture?.Flush();
            if (!host)
                avatarProbe?.Attach(null);
        }

        private void DisconnectGuest()
        {
            nextJoinAt = Time.realtimeSinceStartup + ReconnectDelay;
            manager.Shutdown();
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12, 12, 345, avatarProbe == null ? 278 : 370), GUI.skin.box);
            string task = avatarProbe == null ? "M8-02" : "M8-03";
            GUILayout.Label(host ? $"{task} · Anfitrión" : $"{task} · Invitado");
            GUILayout.Label($"UDP local · puerto {Port} · conexión {connectionNumber}");
            if (avatarProbe != null)
                avatarProbe.DrawPanel();
            else if (networkRaft != null)
            {
                GUILayout.Label($"Posición {networkRaft.transform.position:F2} · {networkRaft.Velocity.magnitude:F2} m/s");
                GUILayout.Label($"Cámaras {networkRaft.Chambers.IntactCount}/4 · Hundimiento {(networkRaft.Chambers.IsSinking ? "sí" : "no")}");
                drive = GUILayout.Toggle(drive, "Empujar la balsa");
                if (host && GUILayout.Button("Pinchar una cámara")) chamberAction = 1;
                if (host && GUILayout.Button("Hundimiento")) chamberAction = 3;
                if (host && GUILayout.Button("Reinflar")) chamberAction = 2;
            }
            else
                GUILayout.Label("Esperando la balsa…");

            if (!host && manager.IsConnectedClient && GUILayout.Button("Desconectar"))
            {
                autoReconnect = false;
                DisconnectGuest();
            }
            if (!host && !autoReconnect && !manager.IsListening && GUILayout.Button("Reconectar"))
                autoReconnect = true;
            GUILayout.EndArea();
        }
    }
}
