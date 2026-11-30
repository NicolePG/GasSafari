using GasSafari.Online;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace GasSafari.Editor
{
    internal static class NetworkRaftPrefabBuilder
    {
        private const string BasePath = "Assets/_Project/Prefabs/Raft/Raft.prefab";
        private const string NetworkPath = "Assets/_Project/Prefabs/Raft/NetworkRaft.prefab";

        [MenuItem("Gas Safari/Setup/Crear variante de balsa online (M8-02)")]
        private static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(NetworkPath) != null)
                return;

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                instance.name = "NetworkRaft";
                instance.AddComponent<NetworkObject>();
                var sync = instance.AddComponent<NetworkTransform>();
                sync.Interpolate = true;
                sync.UseUnreliableDeltas = true;
                sync.UseQuaternionSynchronization = true;
                sync.UseQuaternionCompression = true;
                sync.PositionThreshold = 0.02f;
                sync.RotAngleThreshold = 0.5f;
                sync.SyncScaleX = sync.SyncScaleY = sync.SyncScaleZ = false;
                instance.AddComponent<NetworkRigidbody>();
                instance.AddComponent<RaftCommandChannel>();
                instance.AddComponent<NetworkRaft>();
                instance.AddComponent<NetworkCrew>();
                PrefabUtility.SaveAsPrefabAsset(instance, NetworkPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
