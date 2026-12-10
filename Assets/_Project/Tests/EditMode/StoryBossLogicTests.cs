using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using NUnit.Framework;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace GasSafari.Tests
{
    // PV-86: vida, daño, anti soft-lock, derrota, ventana de equipo y velocidad W/↑ de los jefes de Historia.
    public class StoryBossLogicTests
    {
        private const string BalancePath = "Assets/_Project/Data/Balance/BalanceConfig.asset";

        [Test]
        public void Damage_ClampsAndDefeatsAtZero()
        {
            var health = new BossHealth(60f);
            Assert.AreEqual(6f, health.Damage(6f));
            Assert.AreEqual(54f, health.Current);
            Assert.AreEqual(0f, health.Damage(-3f));
            Assert.AreEqual(54f, health.Damage(100f), "solo se aplica lo que queda");
            Assert.IsTrue(health.IsDefeated);
            Assert.AreEqual(0f, health.Damage(5f), "un jefe vencido no recibe más daño");
            Assert.AreEqual(0f, health.Normalized);
        }

        [Test]
        public void GiveUp_AfterTimeoutOnlyWhileAlive()
        {
            var health = new BossHealth(100f);
            for (int i = 0; i < 89; i++)
                Assert.IsFalse(health.Tick(1f, 90f));
            Assert.IsTrue(health.Tick(1f, 90f), "a los 90 s se rinde y libera el cauce");

            var beaten = new BossHealth(10f);
            beaten.Damage(10f);
            Assert.IsFalse(beaten.Tick(200f, 90f), "vencido no cuenta como rendición");
        }

        [Test]
        public void TeamWindow_NeedsADifferentThrowerInTime()
        {
            var window = new TeamHitWindow(2f);
            Assert.IsFalse(window.Register(0, 10f));
            Assert.IsFalse(window.Register(0, 10.5f), "el mismo animal no hace combo");
            Assert.IsTrue(window.Register(1, 11.5f), "otro animal dentro de 2 s");
            Assert.IsFalse(window.Register(2, 14f), "fuera de la ventana");
        }

        [Test]
        public void Replica_TakesHostHealth()
        {
            var health = new BossHealth(200f);
            health.ApplyReplica(35f, 200f);
            Assert.AreEqual(35f, health.Current);
            health.ApplyReplica(-4f, 200f);
            Assert.IsTrue(health.IsDefeated);
        }

        [Test]
        public void Snapshot_RoundTripsWhatGuestsDraw()
        {
            var state = new StoryBossState
            {
                Kind = StoryBossKind.Dragon,
                Phase = BossPhase.Fighting,
                PhaseTime = 12.5f,
                Health = 140f,
                MaxHealth = 200f,
                Anchor = new Vector3(4f, 1f, 90f),
                Yaw = 30f,
                Width = 14f,
                Ammo = 5,
                Hits = 9,
                TeamHits = 2,
                AttackMask = 2,
                AttackStage = 1,
                AttackProgress = 0.4f,
                BodyPosition = new Vector3(4f, 9f, 99f),
                BodyYaw = 210f
            };
            state.TelegraphOn[1] = true;
            state.TelegraphCenter[1] = new Vector3(1f, 1f, 80f);
            state.TelegraphSize[1] = new Vector3(4f, 0f, 4f);
            state.TelegraphProgress[1] = 0.7f;
            state.ShotKind[3] = BossShot.Fireball;
            state.ShotPosition[3] = new Vector3(2f, 5f, 85f);
            state.PickupOn[0] = true;
            state.PickupPosition[0] = new Vector3(-2f, 1f, 70f);

            var copy = new StoryBossState();
            using (var owner = new FastBufferWriter(64, Allocator.Temp, 4096))
            {
                var writer = owner;
                state.Write(ref writer);
                using (var source = new FastBufferReader(writer, Allocator.Temp))
                {
                    var reader = source;
                    copy.Read(ref reader);
                }
            }

            Assert.AreEqual(StoryBossKind.Dragon, copy.Kind);
            Assert.AreEqual(BossPhase.Fighting, copy.Phase);
            Assert.AreEqual(140f, copy.Health);
            Assert.AreEqual(200f, copy.MaxHealth);
            Assert.AreEqual(9, copy.Hits);
            Assert.AreEqual(2, copy.TeamHits);
            Assert.AreEqual(state.BodyPosition, copy.BodyPosition);
            Assert.IsTrue(copy.TelegraphOn[1]);
            Assert.IsFalse(copy.TelegraphOn[0]);
            Assert.AreEqual(0.7f, copy.TelegraphProgress[1], 1e-4f);
            Assert.AreEqual(BossShot.Fireball, copy.ShotKind[3]);
            Assert.AreEqual(BossShot.None, copy.ShotKind[0]);
            Assert.AreEqual(state.ShotPosition[3], copy.ShotPosition[3]);
            Assert.IsTrue(copy.PickupOn[0]);
            Assert.AreEqual(state.PickupPosition[0], copy.PickupPosition[0]);
        }

        [Test]
        public void Balance_BossValuesAndForwardSpeed()
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            Assert.NotNull(balance);
            Assert.AreEqual(1.35f, balance.keyboardForwardMultiplier, 1e-4f, "W/↑ +12,5 % sobre PV-85 (×1,2)");
            Assert.AreEqual(12f, balance.maxWaterSpeed, 1e-4f, "el tope de agua no cambia (sin túneles)");
            Assert.AreEqual(120f, balance.bossGiveUpTime, 1e-4f, "v1.1: rendición a los 120 s");
            Assert.Greater(balance.dragonRamDamage, 0f, "v1.1: embestir al dragón también le quita vida");
            Assert.IsTrue(balance.onlineStoryBosses, "los jefes también van online");
            Assert.Greater(balance.octopusTeamBonus, 0f);
            Assert.Greater(balance.dragonSuperFartDamage, balance.dragonSyncDamage);
            Assert.Greater(balance.dragonSyncDamage, balance.dragonBlastDamage);
        }

        [TestCase("W1-1", StoryBossKind.Octopus, 90f)]
        [TestCase("W1-2", StoryBossKind.Octopus, 120f)]
        [TestCase("W1-3", StoryBossKind.Octopus, 150f)]
        [TestCase("W1-4", StoryBossKind.Dragon, 270f)]   // v1.1: pulpo +50 %, dragón 1,8 × el pulpo de W1-3
        public void Levels_HaveTheirStoryBoss(string id, StoryBossKind kind, float health)
        {
            var data = AssetDatabase.LoadAssetAtPath<LevelData>($"Assets/_Project/Data/Levels/{id}.asset");
            Assert.NotNull(data);
            Assert.AreEqual(kind, data.StoryBoss);
            Assert.AreEqual(health, data.StoryBossHealth, 1e-4f);
        }

        [Test]
        public void Art_HasOriginalPalette()
        {
            var art = AssetDatabase.LoadAssetAtPath<StoryBossArt>("Assets/_Project/Resources/StoryBossArt.asset");
            Assert.NotNull(art, "Gas Safari/Setup/Crear arte de jefes de Historia");
            Assert.NotNull(art.mango);
            Color skin = art.octopusSkin.GetColor("_BaseColor");
            Assert.Greater(skin.g, skin.r, "pulpo verde azulado, no morado");
            Assert.Greater(skin.b, skin.r);
            Color scales = art.dragonScales.GetColor("_BaseColor");
            Assert.Less(scales.maxColorComponent, 0.15f, "dragón de escamas negras");
            Color eyes = art.dragonEyes.GetColor("_BaseColor");
            Assert.Greater(eyes.r, eyes.g, "ojos ámbar, no verdes");
            Assert.Less(eyes.b, 0.2f);
        }
    }
}
