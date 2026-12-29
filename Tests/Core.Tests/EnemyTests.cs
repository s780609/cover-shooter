using System.Collections.Generic;
using System.Linq;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class EnemyTests
    {
        private List<Shot> shots;

        [SetUp]
        public void SetUp() => shots = new List<Shot>();

        private void Run(Enemy enemy, float seconds)
        {
            for (int i = 0; i < Steps.Count(seconds); i++)
                enemy.Tick(Steps.Dt, shots);
        }

        private void RunUntil(Enemy enemy, EnemyState state, float timeout = 30f)
        {
            for (int i = 0; i < Steps.Count(timeout) && enemy.State != state; i++)
                enemy.Tick(Steps.Dt, shots);
            Assert.That(enemy.State, Is.EqualTo(state));
        }

        /// <summary>把敵人放在指定深度，方便測命中。</summary>
        private static Enemy At(int id, float x, float depth)
        {
            EnemyBalance balance = TestBalance.Rusher();
            balance.stopDepth = depth;
            var enemy = new Enemy(id, balance, x);
            var ignored = new List<Shot>();
            for (int i = 0; i < Steps.Count(10f) && enemy.State == EnemyState.Advancing; i++)
                enemy.Tick(Steps.Dt, ignored);
            Assert.That(enemy.Depth, Is.EqualTo(depth).Within(1e-4f));
            return enemy;
        }

        private static List<int> Hit(List<Enemy> enemies, Enemy aimAt, int pierce)
        {
            ScreenPoint p = Projection.ToScreen(aimAt.X, aimAt.Depth);
            return HitScan.Resolve(enemies, p.X, p.Y, pierce).Select(e => e.Id).ToList();
        }

        [Test]
        public void NewEnemy_StartsFarAwayWithFullHealth()
        {
            var enemy = new Enemy(7, TestBalance.Rusher(), 3f);

            Assert.That(enemy.Id, Is.EqualTo(7));
            Assert.That(enemy.Kind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(enemy.X, Is.EqualTo(3f));
            Assert.That(enemy.Depth, Is.EqualTo(1f));
            Assert.That(enemy.Health, Is.EqualTo(30f));
            Assert.That(enemy.MaxHealth, Is.EqualTo(30f));
        }

        [Test]
        public void Rusher_ReachesCover_ThenAttacksEverySecond()
        {
            var rusher = new Enemy(1, TestBalance.Rusher(), 0f);

            Run(rusher, 8.2f);
            Assert.That(rusher.Depth, Is.GreaterThan(0f), "1 / 0.12 = 8.33 秒才到");
            Assert.That(shots, Is.Empty);

            RunUntil(rusher, EnemyState.Attacking);
            Assert.That(rusher.Depth, Is.EqualTo(0f));

            Run(rusher, 0.9f);
            Assert.That(shots, Is.Empty);
            Run(rusher, 2.2f);
            Assert.That(shots.Count, Is.EqualTo(3));
            Assert.That(shots[0].EnemyId, Is.EqualTo(1));
            Assert.That(shots[0].Damage, Is.EqualTo(8f));
            Assert.That(shots[0].TravelSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void Rifleman_StopsAtDepth_AimsBeforeShooting()
        {
            var rifleman = new Enemy(1, TestBalance.Rifleman(), 0f);

            RunUntil(rifleman, EnemyState.Aiming);
            Assert.That(rifleman.Depth, Is.EqualTo(0.6f).Within(1e-4f));
            Run(rifleman, 1.1f);
            Assert.That(rifleman.State, Is.EqualTo(EnemyState.Aiming));
            Assert.That(shots, Is.Empty);

            Run(rifleman, 0.2f);
            Assert.That(shots.Count, Is.EqualTo(1));
            Assert.That(shots[0].Damage, Is.EqualTo(8f));
            Assert.That(shots[0].TravelSeconds, Is.EqualTo(0.5f));
            Assert.That(shots[0].TimeToImpact, Is.EqualTo(0.5f));
            Assert.That(rifleman.State, Is.Not.EqualTo(EnemyState.Aiming));

            // 第二發也要先瞄準，而且間隔是 2.5 秒
            RunUntil(rifleman, EnemyState.Aiming);
            Assert.That(shots.Count, Is.EqualTo(1));
            Run(rifleman, 1.1f);
            Assert.That(shots.Count, Is.EqualTo(1));
            Run(rifleman, 0.2f);
            Assert.That(shots.Count, Is.EqualTo(2));
        }

        [Test]
        public void Rifleman_AimProgress_FollowsTheRules()
        {
            var rifleman = new Enemy(1, TestBalance.Rifleman(), 0f);
            Assert.That(rifleman.AimProgress, Is.EqualTo(0f));

            RunUntil(rifleman, EnemyState.Aiming);
            Run(rifleman, 0.6f);
            Assert.That(rifleman.AimProgress, Is.EqualTo(0.5f).Within(0.02f));

            Run(rifleman, 0.8f);
            Assert.That(rifleman.State, Is.EqualTo(EnemyState.Attacking));
            Assert.That(rifleman.AimProgress, Is.EqualTo(0f));
        }

        [Test]
        public void Rifleman_ShootsEveryInterval()
        {
            var rifleman = new Enemy(1, TestBalance.Rifleman(), 0f);
            RunUntil(rifleman, EnemyState.Aiming);

            Run(rifleman, 1.3f + 2.5f * 3f);

            Assert.That(shots.Count, Is.EqualTo(4));
        }

        [Test]
        public void Shield_Guarding_TakesTenPercent()
        {
            var shield = new Enemy(1, TestBalance.Shield(), 0f);
            RunUntil(shield, EnemyState.Guarding);

            Assert.That(shield.TakeDamage(10f, 0f, 0f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(shield.Health, Is.EqualTo(79f).Within(1e-4f));
        }

        [Test]
        public void Shield_Exposed_TakesFullDamage()
        {
            var shield = new Enemy(1, TestBalance.Shield(), 0f);
            RunUntil(shield, EnemyState.Exposed);

            Assert.That(shield.TakeDamage(10f, 0f, 0f), Is.EqualTo(10f));
            Assert.That(shield.Health, Is.EqualTo(70f));
        }

        [Test]
        public void Shield_Cycles_GuardThenExposeThenShoot()
        {
            var shield = new Enemy(1, TestBalance.Shield(), 0f);
            RunUntil(shield, EnemyState.Exposed);
            Assert.That(shield.Depth, Is.EqualTo(0.45f).Within(1e-4f));
            Assert.That(shots, Is.Empty);

            Run(shield, 1.1f);
            Assert.That(shield.State, Is.EqualTo(EnemyState.Exposed));
            Assert.That(shots, Is.Empty);

            Run(shield, 0.2f);
            Assert.That(shield.State, Is.EqualTo(EnemyState.Guarding));
            Assert.That(shots.Count, Is.EqualTo(1));
            Assert.That(shots[0].Damage, Is.EqualTo(12f));

            Run(shield, 2.7f);
            Assert.That(shield.State, Is.EqualTo(EnemyState.Guarding));
            Run(shield, 0.3f);
            Assert.That(shield.State, Is.EqualTo(EnemyState.Exposed));
        }

        [Test]
        public void TakeDamage_StopsAtZeroAndDies()
        {
            var enemy = new Enemy(1, TestBalance.Rusher(), 0f);

            Assert.That(enemy.TakeDamage(20f, 0f, 0f), Is.EqualTo(20f));
            Assert.That(enemy.TakeDamage(20f, 0f, 0f), Is.EqualTo(10f), "只算實際扣到的");
            Assert.That(enemy.State, Is.EqualTo(EnemyState.Dead));
            Assert.That(enemy.TakeDamage(20f, 0f, 0f), Is.EqualTo(0f));

            Run(enemy, 15f);
            Assert.That(shots, Is.Empty, "死掉的敵人不會再攻擊");
            Assert.That(enemy.State, Is.EqualTo(EnemyState.Dead));
        }

        [Test]
        public void HitScan_HitsNearestFirst()
        {
            // 0.1 的深度差在畫面上約 0.45 單位，判定範圍會重疊
            Enemy far = At(1, 0f, 0.5f);
            Enemy near = At(2, 0f, 0.4f);

            Assert.That(Hit(new List<Enemy> { far, near }, far, 0), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void HitScan_Pierce1_HitsTwo()
        {
            Enemy a = At(1, 0f, 0.5f);
            Enemy b = At(2, 0f, 0.45f);
            Enemy c = At(3, 0f, 0.4f);

            Assert.That(Hit(new List<Enemy> { a, b, c }, b, 1), Is.EqualTo(new[] { 3, 2 }));
        }

        [Test]
        public void HitScan_Miss_ReturnsEmpty()
        {
            Enemy enemy = At(1, 0f, 0f);

            Assert.That(HitScan.Resolve(new List<Enemy> { enemy }, 5f, 3f, 2), Is.Empty);
        }

        [Test]
        public void HitScan_RadiusShrinksWithDistance()
        {
            Enemy near = At(1, 0f, 0f);
            var far = new Enemy(2, TestBalance.Rusher(), 0f);

            Assert.That(HitScan.Resolve(new List<Enemy> { near }, 0.6f, -2f, 0), Is.Not.Empty);
            Assert.That(HitScan.Resolve(new List<Enemy> { far }, 0.6f, 2.5f, 0), Is.Empty, "遠處半徑是 0.7 × 0.4");
            Assert.That(HitScan.Resolve(new List<Enemy> { far }, 0.25f, 2.5f, 0), Is.Not.Empty);
        }

        [Test]
        public void HitScan_IgnoresDead()
        {
            Enemy dead = At(1, 0f, 0.4f);
            Enemy alive = At(2, 0f, 0.5f);
            dead.TakeDamage(999f, 0f, 0f);

            Assert.That(Hit(new List<Enemy> { dead, alive }, alive, 0), Is.EqualTo(new[] { 2 }));
        }
    }
}
