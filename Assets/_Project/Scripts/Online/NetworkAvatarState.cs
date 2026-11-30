using System;
using GasSafari.Characters;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Online
{
    public struct NetworkAvatarState : INetworkSerializable, IEquatable<NetworkAvatarState>
    {
        private const byte OnBoard = 1 << 3;
        private const byte Blasting = 1 << 4;
        private const byte Charging = 1 << 5;
        private const byte Hopping = 1 << 6;

        public uint Generation;
        public ulong Owner;
        public byte Character;
        public ushort Edge;
        public sbyte Aim;
        public sbyte Movement;
        public byte Gas;
        public byte Flags;
        public byte Charge;
        public float Hop;
        public Vector3 OutsidePosition;
        public ushort OutsideYaw;

        public bool Occupied => Character != 0;
        public bool IsSeated => (Flags & OnBoard) != 0;
        public bool IsBlasting => (Flags & Blasting) != 0;
        public bool IsCharging => (Flags & Charging) != 0;
        public AvatarState State => (AvatarState)(Flags & 7);

        public static ushort EncodeAngle(float degrees) =>
            unchecked((ushort)Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) * (65536f / 360f)));

        public static float DecodeAngle(ushort value) => value * (360f / 65536f);
        public static byte EncodeFraction(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * byte.MaxValue);
        public static sbyte EncodeAxis(float value) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(value, -1f, 1f) * sbyte.MaxValue);

        public static byte PackFlags(AvatarState state, bool seated, bool blasting, bool charging, bool hopping = false) =>
            (byte)((byte)state | (seated ? OnBoard : 0) | (blasting ? Blasting : 0) |
                (charging ? Charging : 0) | (hopping ? Hopping : 0));

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Generation);
            serializer.SerializeValue(ref Character);
            if (!Occupied)
                return;

            serializer.SerializeValue(ref Owner);
            serializer.SerializeValue(ref Edge);
            serializer.SerializeValue(ref Aim);
            serializer.SerializeValue(ref Movement);
            serializer.SerializeValue(ref Gas);
            serializer.SerializeValue(ref Flags);
            if (IsCharging)
                serializer.SerializeValue(ref Charge);
            if ((Flags & Hopping) != 0)
                serializer.SerializeValue(ref Hop);
            if (!IsSeated)
            {
                serializer.SerializeValue(ref OutsidePosition);
                serializer.SerializeValue(ref OutsideYaw);
            }
        }

        public bool Equals(NetworkAvatarState other) =>
            Generation == other.Generation && Character == other.Character && Owner == other.Owner &&
            Edge == other.Edge && Aim == other.Aim && Movement == other.Movement && Gas == other.Gas &&
            Flags == other.Flags && Charge == other.Charge && Hop.Equals(other.Hop) && OutsidePosition.Equals(other.OutsidePosition) &&
            OutsideYaw == other.OutsideYaw;
    }
}
