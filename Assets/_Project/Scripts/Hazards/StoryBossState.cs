using GasSafari.Level;
using Unity.Netcode;
using UnityEngine;

namespace GasSafari.Hazards
{
    internal enum BossPhase : byte { Waiting, Entering, Fighting, Defeated, Retreating, Gone }

    internal enum BossShot : byte { None, Mango, Fart, BigFart, Fireball }

    // Lo que hace falta para dibujar el jefe. El anfitrión lo simula; el invitado lo recibe 10 veces por segundo (PV-86).
    internal sealed class StoryBossState
    {
        internal const int Telegraphs = 3;
        internal const int Shots = 12;
        internal const int Pickups = 6;

        internal StoryBossKind Kind;
        internal BossPhase Phase;
        internal float PhaseTime;
        internal float Health;
        internal float MaxHealth;
        internal Vector3 Anchor;
        internal float Yaw;
        internal float Width;
        internal byte Ammo;
        internal ushort Hits;
        internal ushort TeamHits;
        // Pulpo: carriles atacados (bits), etapa 0 nada, 1 aviso, 2 golpe. Dragón: acción 0 vuelo, 1 fuego, 2 picada.
        internal byte AttackMask;
        internal byte AttackStage;
        internal float AttackProgress;
        internal Vector3 BodyPosition;
        internal float BodyYaw;

        internal readonly bool[] TelegraphOn = new bool[Telegraphs];
        internal readonly Vector3[] TelegraphCenter = new Vector3[Telegraphs];
        // x = ancho (m), y = giro (grados), z = largo (m). Ancho y largo iguales: círculo.
        internal readonly Vector3[] TelegraphSize = new Vector3[Telegraphs];
        internal readonly float[] TelegraphProgress = new float[Telegraphs];
        internal readonly BossShot[] ShotKind = new BossShot[Shots];
        internal readonly Vector3[] ShotPosition = new Vector3[Shots];
        internal readonly bool[] PickupOn = new bool[Pickups];
        internal readonly Vector3[] PickupPosition = new Vector3[Pickups];

        internal Quaternion Heading => Quaternion.Euler(0f, Yaw, 0f);
        internal bool IsVisible => Phase != BossPhase.Waiting && Phase != BossPhase.Gone;
        internal bool IsFighting => Phase == BossPhase.Fighting;

        internal void Write(ref FastBufferWriter writer)
        {
            writer.WriteValueSafe((byte)Kind);
            writer.WriteValueSafe((byte)Phase);
            writer.WriteValueSafe(PhaseTime);
            writer.WriteValueSafe(Health);
            writer.WriteValueSafe(MaxHealth);
            writer.WriteValueSafe(Anchor);
            writer.WriteValueSafe(Yaw);
            writer.WriteValueSafe(Width);
            writer.WriteValueSafe(Ammo);
            writer.WriteValueSafe(Hits);
            writer.WriteValueSafe(TeamHits);
            writer.WriteValueSafe(AttackMask);
            writer.WriteValueSafe(AttackStage);
            writer.WriteValueSafe(AttackProgress);
            writer.WriteValueSafe(BodyPosition);
            writer.WriteValueSafe(BodyYaw);
            writer.WriteValueSafe(Mask(TelegraphOn));
            for (int i = 0; i < Telegraphs; i++)
                if (TelegraphOn[i])
                {
                    writer.WriteValueSafe(TelegraphCenter[i]);
                    writer.WriteValueSafe(TelegraphSize[i]);
                    writer.WriteValueSafe(TelegraphProgress[i]);
                }
            ushort shots = 0;
            for (int i = 0; i < Shots; i++)
                if (ShotKind[i] != BossShot.None)
                    shots |= (ushort)(1 << i);
            writer.WriteValueSafe(shots);
            for (int i = 0; i < Shots; i++)
                if (ShotKind[i] != BossShot.None)
                {
                    writer.WriteValueSafe((byte)ShotKind[i]);
                    writer.WriteValueSafe(ShotPosition[i]);
                }
            writer.WriteValueSafe(Mask(PickupOn));
            for (int i = 0; i < Pickups; i++)
                if (PickupOn[i])
                    writer.WriteValueSafe(PickupPosition[i]);
        }

        internal void Read(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte kind);
            reader.ReadValueSafe(out byte phase);
            Kind = (StoryBossKind)kind;
            Phase = (BossPhase)phase;
            reader.ReadValueSafe(out PhaseTime);
            reader.ReadValueSafe(out Health);
            reader.ReadValueSafe(out MaxHealth);
            reader.ReadValueSafe(out Anchor);
            reader.ReadValueSafe(out Yaw);
            reader.ReadValueSafe(out Width);
            reader.ReadValueSafe(out Ammo);
            reader.ReadValueSafe(out Hits);
            reader.ReadValueSafe(out TeamHits);
            reader.ReadValueSafe(out AttackMask);
            reader.ReadValueSafe(out AttackStage);
            reader.ReadValueSafe(out AttackProgress);
            reader.ReadValueSafe(out BodyPosition);
            reader.ReadValueSafe(out BodyYaw);
            reader.ReadValueSafe(out byte telegraphs);
            for (int i = 0; i < Telegraphs; i++)
            {
                TelegraphOn[i] = (telegraphs & 1 << i) != 0;
                if (!TelegraphOn[i])
                    continue;
                reader.ReadValueSafe(out TelegraphCenter[i]);
                reader.ReadValueSafe(out TelegraphSize[i]);
                reader.ReadValueSafe(out TelegraphProgress[i]);
            }
            reader.ReadValueSafe(out ushort shots);
            for (int i = 0; i < Shots; i++)
            {
                if ((shots & 1 << i) == 0)
                {
                    ShotKind[i] = BossShot.None;
                    continue;
                }
                reader.ReadValueSafe(out byte shot);
                ShotKind[i] = (BossShot)shot;
                reader.ReadValueSafe(out ShotPosition[i]);
            }
            reader.ReadValueSafe(out byte pickups);
            for (int i = 0; i < Pickups; i++)
            {
                PickupOn[i] = (pickups & 1 << i) != 0;
                if (PickupOn[i])
                    reader.ReadValueSafe(out PickupPosition[i]);
            }
        }

        private static byte Mask(bool[] flags)
        {
            byte mask = 0;
            for (int i = 0; i < flags.Length; i++)
                if (flags[i])
                    mask |= (byte)(1 << i);
            return mask;
        }
    }
}
