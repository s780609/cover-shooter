using System.Collections.Generic;
using System.Linq;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class BossTests
    {
        private Boss boss;
        private List<Shot> shots;

        /// <summary>每個測試都從 Boss 剛走到定點開始。</summary>
        [SetUp]
        public void SetUp()
        {
            boss = new Boss(1, TestBalance.Boss(), 0f);
            shots = new List<Shot>();
            Assert.That(boss.State, Is.EqualTo(EnemyState.Advancing));
            for (int i = 0; i < Steps.Count(10f) && boss.State == EnemyState.Advancing; i++)
                boss.Tick(Steps.Dt, shots);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Attacking));
            Assert.That(boss.Depth, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(shots, Is.Empty);
        }

        private void Run(float seconds)
        {
            for (int i = 0; i < Steps.Count(seconds); i++)
                boss.Tick(Steps.Dt, shots);
        }

        private void RunToCharge()
        {
            for (int i = 0; i < Steps.Count(30f) && boss.State != EnemyState.Charging; i++)
                boss.Tick(Steps.Dt, shots);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Charging));
            shots.Clear();
        }

        private float HitWeakPoint(float damage) => boss.TakeDamage(damage, boss.WeakPoint.X, boss.WeakPoint.Y);

        /// <summary>打在身體下緣，離弱點很遠。</summary>
        private float HitBody(float damage)
        {
            ScreenPoint p = Projection.ToScreen(boss.X, boss.Depth);
            return boss.TakeDamage(damage, p.X, p.Y - 0.9f);
        }

        [Test]
        public void ShootsAtInterval()
        {
            Run(1.4f);
            Assert.That(shots, Is.Empty);
            Run(3.2f);
            Assert.That(shots.Count, Is.EqualTo(3));
            Assert.That(shots.All(s => s.Damage == 10f), Is.True);
        }

        [Test]
        public void ChargesEvery12Seconds()
        {
            Run(11.9f);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Attacking));
            Run(0.2f);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Charging));

            Run(2f);
            Assert.That(boss.ChargeProgress, Is.EqualTo(0.5f).Within(0.05f));
            Run(9.8f);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Attacking));
            Run(0.2f);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Charging));
        }

        [Test]
        public void WeakPointHit_DealsDouble()
        {
            RunToCharge();

            Assert.That(HitWeakPoint(10f), Is.EqualTo(20f));
            Assert.That(boss.Health, Is.EqualTo(1480f));
            Assert.That(boss.BreakRemaining, Is.EqualTo(130f));
        }

        [Test]
        public void WeakPoint_OnlyExistsWhileCharging()
        {
            RunToCharge();
            ScreenPoint weak = boss.WeakPoint;
            Run(4.1f);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Attacking));

            Assert.That(boss.TakeDamage(10f, weak.X, weak.Y), Is.EqualTo(10f));
        }

        [Test]
        public void BodyHit_DoesNotCountTowardBreak()
        {
            RunToCharge();

            Assert.That(HitBody(100f), Is.EqualTo(100f));
            Assert.That(boss.BreakRemaining, Is.EqualTo(150f));
            Assert.That(boss.State, Is.EqualTo(EnemyState.Charging));
        }

        [Test]
        public void Break150_CancelsUltimate()
        {
            RunToCharge();

            HitWeakPoint(74f);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Charging));
            Assert.That(boss.WasInterrupted, Is.False);
            HitWeakPoint(1f);
            Assert.That(boss.State, Is.Not.EqualTo(EnemyState.Charging));
            Assert.That(boss.WasInterrupted, Is.True);

            Run(5f);
            Assert.That(boss.WasInterrupted, Is.False, "只在被打斷的那次更新為真");
            Assert.That(shots.Any(s => s.Damage == 150f), Is.False);
        }

        [Test]
        public void BreakProgress_ResetsEachCharge()
        {
            RunToCharge();
            HitWeakPoint(50f);
            Run(4.1f);

            RunToCharge();

            Assert.That(boss.BreakRemaining, Is.EqualTo(150f));
        }

        [Test]
        public void Interrupted_IsIdleFor2Seconds()
        {
            RunToCharge();
            HitWeakPoint(75f);

            Run(1.9f);
            Assert.That(shots, Is.Empty);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Exposed));
            Run(0.2f);
            Assert.That(boss.State, Is.EqualTo(EnemyState.Attacking));
            Run(1.5f);
            Assert.That(shots.Count, Is.EqualTo(1));
        }

        [Test]
        public void UnbrokenCharge_Emits150Shot()
        {
            RunToCharge();

            Run(3.9f);
            Assert.That(shots, Is.Empty);
            Run(0.2f);
            Assert.That(shots.Count, Is.EqualTo(1));
            Assert.That(shots[0].Damage, Is.EqualTo(150f));
            Assert.That(boss.State, Is.EqualTo(EnemyState.Attacking));
        }

        [Test]
        public void DoesNotShootWhileCharging()
        {
            RunToCharge();

            Run(3.9f);

            Assert.That(boss.State, Is.EqualTo(EnemyState.Charging));
            Assert.That(shots, Is.Empty);
        }

        [Test]
        public void KilledWhileCharging_NeverFires()
        {
            RunToCharge();
            HitBody(9999f);

            Run(10f);

            Assert.That(boss.State, Is.EqualTo(EnemyState.Dead));
            Assert.That(shots, Is.Empty);
        }

        [Test]
        public void KillingWeakPointHit_IsDeathNotInterrupt()
        {
            RunToCharge();

            HitWeakPoint(9999f);

            Assert.That(boss.State, Is.EqualTo(EnemyState.Dead));
            Assert.That(boss.WasInterrupted, Is.False);
        }
    }
}
