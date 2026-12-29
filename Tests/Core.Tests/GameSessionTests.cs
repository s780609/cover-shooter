using System.Collections.Generic;
using System.Linq;
using System.Text;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class GameSessionTests
    {
        private static readonly PlayerInput Released = new PlayerInput();

        private static GameSession Started(Balance balance = null, int seed = 1)
        {
            var session = new GameSession(balance ?? TestBalance.Session(), seed);
            session.Start();
            return session;
        }

        /// <summary>按住並瞄準第一個活著的敵人；沒有敵人就瞄準空地。</summary>
        private static PlayerInput HoldOnEnemy(GameSession session)
        {
            Enemy target = session.Enemies.FirstOrDefault();
            if (target == null)
                return new PlayerInput { Held = true, AimX = 0f, AimY = 4f };
            ScreenPoint p = Projection.ToScreen(target.X, target.Depth);
            return new PlayerInput { Held = true, AimX = p.X, AimY = p.Y };
        }

        private static void ClearWave(GameSession session)
        {
            session.Tick(Steps.Dt, Released);
            for (int i = 0; i < Steps.Count(60f) && session.Phase == SessionPhase.Fighting; i++)
            {
                PlayerInput input = HoldOnEnemy(session);
                input.Held = session.Weapon.Ammo > 0 && !session.Weapon.IsReloading;
                session.Tick(Steps.Dt, input);
            }
        }

        private static void Run(GameSession session, float seconds, PlayerInput input)
        {
            for (int i = 0; i < Steps.Count(seconds); i++)
                session.Tick(Steps.Dt, input);
        }

        [Test]
        public void NewSession_WaitsForStart()
        {
            var session = new GameSession(TestBalance.Session(), 1);
            Run(session, 1f, Released);

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Ready));
            Assert.That(session.Enemies, Is.Empty);

            session.Start();
            session.Tick(Steps.Dt, Released);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Fighting));
            Assert.That(session.WaveNumber, Is.EqualTo(1));
            Assert.That(session.Enemies.Count, Is.EqualTo(1));
        }

        [Test]
        public void Spawns_InterleaveKindsAtInterval()
        {
            Balance balance = TestBalance.Session();
            balance.waves[0] = TestBalance.Wave(2f, false, TestBalance.Group("Rusher", 4), TestBalance.Group("Rifleman", 2));
            GameSession session = Started(balance);

            session.Tick(Steps.Dt, Released);
            Assert.That(session.Enemies.Count, Is.EqualTo(1));
            Run(session, 1.9f, Released);
            Assert.That(session.Enemies.Count, Is.EqualTo(1));
            Run(session, 8.2f, Released);

            List<EnemyKind> order = session.Enemies.OrderBy(e => e.Id).Select(e => e.Kind).ToList();
            Assert.That(order.Count, Is.EqualTo(6));
            Assert.That(order.Count(k => k == EnemyKind.Rifleman), Is.EqualTo(2));
            Assert.That(order.Take(3), Has.Member(EnemyKind.Rifleman), "稀有的種類要平均分散");
            Assert.That(order.Skip(3), Has.Member(EnemyKind.Rifleman));
            Assert.That(session.Enemies.All(e => e.X >= -5f && e.X <= 5f), Is.True);
        }

        [Test]
        public void ClearingWave_OffersThreeDistinctUpgrades()
        {
            GameSession session = Started();

            ClearWave(session);

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.ChoosingUpgrade));
            Assert.That(session.Offers.Select(o => o.Id).Distinct().Count(), Is.EqualTo(3));
            Assert.That(session.DrainEvents().Any(e => e.Type == GameEventType.WaveCleared), Is.True);
        }

        [Test]
        public void Wave_IsNotClearedWhileEnemiesRemainToSpawn()
        {
            Balance balance = TestBalance.Session();
            balance.waves[0] = TestBalance.Wave(8f, false, TestBalance.Group("Rusher", 2));
            GameSession session = Started(balance);
            session.Tick(Steps.Dt, Released);

            for (int i = 0; i < Steps.Count(3f); i++)
                session.Tick(Steps.Dt, HoldOnEnemy(session));

            Assert.That(session.Enemies, Is.Empty);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Fighting));
        }

        [Test]
        public void ChooseUpgrade_StartsNextWave()
        {
            GameSession session = Started();
            ClearWave(session);
            session.DrainEvents();

            session.ChooseUpgrade(0);

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Fighting));
            Assert.That(session.WaveNumber, Is.EqualTo(2));
            Assert.That(session.Offers, Is.Empty);
            Assert.That(session.DrainEvents().Any(e => e.Type == GameEventType.WaveStarted), Is.True);
        }

        [Test]
        public void ChooseUpgrade_AppliesTheChosenOne()
        {
            foreach (int index in new[] { 0, 1, 2 })
            {
                GameSession session = Started();
                ClearWave(session);
                string id = session.Offers[index].Id;
                var expected = new Weapon(TestBalance.Weapon());
                Upgrades.Apply(id, TestBalance.Upgrades(), expected, new Defender(TestBalance.Defender()));

                session.ChooseUpgrade(index);

                Assert.That(session.Weapon.Damage, Is.EqualTo(expected.Damage));
                Assert.That(session.Weapon.FireRate, Is.EqualTo(expected.FireRate));
                Assert.That(session.Weapon.MagazineSize, Is.EqualTo(expected.MagazineSize));
                Assert.That(session.Weapon.ReloadSeconds, Is.EqualTo(expected.ReloadSeconds));
                Assert.That(session.Weapon.Pierce, Is.EqualTo(expected.Pierce));
            }
        }

        [Test]
        public void ChooseUpgrade_InvalidIndexOrPhase_IsIgnored()
        {
            GameSession session = Started();
            session.ChooseUpgrade(0);
            Assert.That(session.WaveNumber, Is.EqualTo(1));

            ClearWave(session);
            session.ChooseUpgrade(-1);
            session.ChooseUpgrade(3);

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.ChoosingUpgrade));
            Assert.That(session.WaveNumber, Is.EqualTo(1));
        }

        private static GameSession AtBossWave(Balance balance = null)
        {
            GameSession session = Started(balance);
            for (int wave = 1; wave < 5; wave++)
            {
                ClearWave(session);
                session.ChooseUpgrade(0);
            }
            Assert.That(session.WaveNumber, Is.EqualTo(5));
            session.DrainEvents();
            session.Tick(Steps.Dt, Released);
            Assert.That(session.Enemies.Single().Kind, Is.EqualTo(EnemyKind.Boss));
            return session;
        }

        [Test]
        public void Wave5_BossDeath_Wins()
        {
            Balance balance = TestBalance.Session();
            balance.boss.health = 100f;
            GameSession session = AtBossWave(balance);

            ClearWave(session);

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Won));
            Assert.That(session.DrainEvents().Count(e => e.Type == GameEventType.Won), Is.EqualTo(1));
        }

        [Test]
        public void BossWave_KeepsSendingReinforcements()
        {
            Balance balance = TestBalance.Session();
            balance.defender.maxCover = 9999f;
            GameSession session = AtBossWave(balance);

            Run(session, 9.8f, Released);
            Assert.That(session.Enemies.Count, Is.EqualTo(1));
            Run(session, 20.4f, Released);

            Assert.That(session.Enemies.Count(e => e.Kind == EnemyKind.Rusher), Is.EqualTo(3));
        }

        [Test]
        public void Boss_ReportsChargeAndInterrupt()
        {
            GameSession session = AtBossWave();
            var boss = (Boss)session.Enemies.Single();
            for (int i = 0; i < Steps.Count(30f) && boss.State != EnemyState.Charging; i++)
                session.Tick(Steps.Dt, Released);
            Assert.That(session.DrainEvents().Count(e => e.Type == GameEventType.BossCharging), Is.EqualTo(1));

            for (int i = 0; i < Steps.Count(3f) && boss.State == EnemyState.Charging; i++)
                session.Tick(Steps.Dt, new PlayerInput { Held = true, AimX = boss.WeakPoint.X, AimY = boss.WeakPoint.Y });

            Assert.That(boss.State, Is.EqualTo(EnemyState.Exposed));
            Assert.That(session.DrainEvents().Count(e => e.Type == GameEventType.BossInterrupted), Is.EqualTo(1));
        }

        [Test]
        public void ZeroHealth_Loses()
        {
            GameSession session = Started();

            Run(session, 60f, Released);

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Lost));
            List<GameEvent> events = session.DrainEvents();
            Assert.That(events.Count(e => e.Type == GameEventType.Lost), Is.EqualTo(1));
            Assert.That(events.Count(e => e.Type == GameEventType.CoverBroken), Is.EqualTo(1));
            Assert.That(events.Any(e => e.Type == GameEventType.CoverHit), Is.True);
            Assert.That(events.Any(e => e.Type == GameEventType.PlayerHit), Is.True);
        }

        [Test]
        public void Restart_DoesNotReuseEnemyIds()
        {
            // 畫面用編號對應敵人，重複的話新敵人會沿用上一局的畫面
            GameSession session = Started();
            Run(session, 5f, Released);
            var before = new HashSet<int>();
            foreach (Enemy enemy in session.Enemies)
                before.Add(enemy.Id);
            Assert.That(before, Is.Not.Empty);

            session.Restart(2);
            Run(session, 5f, Released);

            Assert.That(session.Enemies, Is.Not.Empty);
            foreach (Enemy enemy in session.Enemies)
                Assert.That(before, Does.Not.Contain(enemy.Id));
        }

        [Test]
        public void Restart_ResetsUpgradesAndHealth()
        {
            GameSession session = Started();
            ClearWave(session);
            session.ChooseUpgrade(0);
            Run(session, 60f, Released);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Lost));

            session.Restart(2);

            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Fighting));
            Assert.That(session.WaveNumber, Is.EqualTo(1));
            Assert.That(session.Enemies, Is.Empty);
            Assert.That(session.IncomingShots, Is.Empty);
            Assert.That(session.Defender.Health, Is.EqualTo(100f));
            Assert.That(session.Defender.Cover, Is.EqualTo(200f));
            Assert.That(session.Weapon.Ammo, Is.EqualTo(24));
            Assert.That(session.Weapon.Damage, Is.EqualTo(10f));
            Assert.That(session.Weapon.FireRate, Is.EqualTo(8f));
            Assert.That(session.Weapon.MagazineSize, Is.EqualTo(24));
            Assert.That(session.Weapon.ReloadSeconds, Is.EqualTo(1.2f));
            Assert.That(session.Weapon.Pierce, Is.EqualTo(0));
        }

        [Test]
        public void HeldAtStart_DoesNotPeekUntilReleased()
        {
            GameSession session = Started();
            var held = new PlayerInput { Held = true };

            Run(session, 0.5f, held);
            Assert.That(session.IsPeeking, Is.False);
            Assert.That(session.Weapon.Ammo, Is.EqualTo(24));

            session.Tick(Steps.Dt, Released);
            session.Tick(Steps.Dt, held);
            Assert.That(session.IsPeeking, Is.True);
        }

        [Test]
        public void HeldThroughWaveEnd_DoesNotPeekUntilReleased()
        {
            GameSession session = Started();
            session.Tick(Steps.Dt, Released);
            for (int i = 0; i < Steps.Count(30f) && session.Phase == SessionPhase.Fighting; i++)
                session.Tick(Steps.Dt, HoldOnEnemy(session));
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.ChoosingUpgrade));
            Assert.That(session.IsPeeking, Is.False);

            // 手指一直沒放開
            session.Tick(Steps.Dt, HoldOnEnemy(session));
            session.ChooseUpgrade(0);
            Run(session, 0.5f, new PlayerInput { Held = true });
            Assert.That(session.IsPeeking, Is.False);

            session.Tick(Steps.Dt, Released);
            session.Tick(Steps.Dt, new PlayerInput { Held = true });
            Assert.That(session.IsPeeking, Is.True);
        }

        [Test]
        public void HugeDelta_AdvancesAtMostPointOneSecond()
        {
            GameSession session = Started();
            session.Tick(Steps.Dt, Released);
            float before = session.Enemies[0].Depth;

            session.Tick(30f, Released);

            Assert.That(before - session.Enemies[0].Depth, Is.EqualTo(0.12f * 0.1f).Within(1e-4f));
            Assert.That(session.Defender.Health, Is.EqualTo(100f));
        }

        [Test]
        public void LargeDelta_MatchesSmallSteps()
        {
            GameSession coarse = Started();
            GameSession fine = Started();

            for (int i = 0; i < 100; i++)
                coarse.Tick(0.1f, Released);
            Run(fine, 10f, Released);

            Assert.That(coarse.Defender.Cover, Is.EqualTo(fine.Defender.Cover));
            Assert.That(coarse.Enemies.Count, Is.EqualTo(fine.Enemies.Count));
        }

        [Test]
        public void Ducking_MakesTravellingShotHitCover()
        {
            Balance balance = TestBalance.Session();
            balance.waves[0] = TestBalance.Wave(1f, false, TestBalance.Group("Rifleman", 1));
            var missing = new PlayerInput { Held = true, AimX = 0f, AimY = -4f };

            foreach (bool duck in new[] { false, true })
            {
                GameSession session = Started(balance);
                session.Tick(Steps.Dt, Released);
                for (int i = 0; i < Steps.Count(20f) && session.IncomingShots.Count == 0; i++)
                    session.Tick(Steps.Dt, missing);
                Assert.That(session.IncomingShots.Count, Is.EqualTo(1));

                Run(session, 0.6f, duck ? Released : missing);

                Assert.That(session.IncomingShots, Is.Empty);
                Assert.That(session.Defender.Health, Is.EqualTo(duck ? 100f : 92f));
                Assert.That(session.Defender.Cover, Is.EqualTo(duck ? 192f : 200f));
            }
        }

        [Test]
        public void Events_DescribeHitsKillsAndReload()
        {
            GameSession session = Started();
            ClearWave(session);

            List<GameEvent> events = session.DrainEvents();

            Assert.That(events[0].Type, Is.EqualTo(GameEventType.WaveStarted));
            Assert.That(events.Count(e => e.Type == GameEventType.ShotFired), Is.EqualTo(3));
            Assert.That(events.Where(e => e.Type == GameEventType.EnemyHit).Sum(e => e.Amount), Is.EqualTo(30f));
            Assert.That(events.Count(e => e.Type == GameEventType.EnemyDied), Is.EqualTo(1));
            Assert.That(session.DrainEvents(), Is.Empty, "取出後就清空");

            session.ChooseUpgrade(0);
            Run(session, 1.5f, Released);
            events = session.DrainEvents();
            Assert.That(events.Count(e => e.Type == GameEventType.ReloadStarted), Is.EqualTo(1));
            Assert.That(events.Count(e => e.Type == GameEventType.ReloadFinished), Is.EqualTo(1));
        }

        [Test]
        public void ShootingRaisedShield_ReportsBlocked()
        {
            Balance balance = TestBalance.Session();
            balance.waves[0] = TestBalance.Wave(1f, false, TestBalance.Group("Shield", 1));
            GameSession session = Started(balance);
            session.Tick(Steps.Dt, Released);

            for (int i = 0; i < 5; i++)
                session.Tick(Steps.Dt, HoldOnEnemy(session));

            List<GameEvent> events = session.DrainEvents();
            Assert.That(events.Count(e => e.Type == GameEventType.EnemyBlocked), Is.EqualTo(1));
            Assert.That(events.Any(e => e.Type == GameEventType.EnemyHit), Is.False);
        }

        [Test]
        public void SameSeed_ProducesSameRun()
        {
            Assert.That(Trace(5), Is.EqualTo(Trace(5)));
            Assert.That(Trace(5), Is.Not.EqualTo(Trace(6)));
        }

        private static string Trace(int seed)
        {
            GameSession session = Started(TestBalance.Session(), seed);
            var trace = new StringBuilder();
            for (int wave = 1; wave < 5; wave++)
            {
                ClearWave(session);
                foreach (UpgradeOption offer in session.Offers)
                    trace.Append(offer.Id).Append(' ');
                foreach (GameEvent e in session.DrainEvents())
                    trace.Append(e.Type).Append(e.EnemyId).Append(' ').Append(e.X).Append(' ').Append(e.Y).Append(' ').Append(e.Amount).Append('\n');
                session.ChooseUpgrade(1);
            }
            return trace.ToString();
        }
    }
}
