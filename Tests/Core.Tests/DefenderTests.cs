using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class DefenderTests
    {
        private static Defender Create() => new Defender(TestBalance.Defender());

        [Test]
        public void HitWhilePeeking_DamagesHealthOnly()
        {
            Defender defender = Create();

            defender.TakeHit(30f, true);

            Assert.That(defender.Health, Is.EqualTo(70f));
            Assert.That(defender.Cover, Is.EqualTo(200f));
        }

        [Test]
        public void HitWhileDucked_DamagesCoverOnly()
        {
            Defender defender = Create();

            defender.TakeHit(30f, false);

            Assert.That(defender.Health, Is.EqualTo(100f));
            Assert.That(defender.Cover, Is.EqualTo(170f));
        }

        [Test]
        public void CoverOverflow_GoesToHealth()
        {
            Defender defender = Create();
            defender.TakeHit(190f, false);

            defender.TakeHit(30f, false);

            Assert.That(defender.Cover, Is.EqualTo(0f));
            Assert.That(defender.Health, Is.EqualTo(80f));
        }

        [Test]
        public void HealthNeverGoesBelowZero_AndMeansDead()
        {
            Defender defender = Create();
            Assert.That(defender.IsDead, Is.False);

            defender.TakeHit(999f, true);

            Assert.That(defender.Health, Is.EqualTo(0f));
            Assert.That(defender.IsDead, Is.True);
        }

        [Test]
        public void RepairAndHeal_ClampToMax()
        {
            Defender defender = Create();
            defender.TakeHit(50f, true);
            defender.TakeHit(50f, false);

            defender.Heal(20f);
            defender.RepairCover(20f);
            Assert.That(defender.Health, Is.EqualTo(70f));
            Assert.That(defender.Cover, Is.EqualTo(170f));

            defender.Heal(999f);
            defender.RepairCover(999f);
            Assert.That(defender.Health, Is.EqualTo(100f));
            Assert.That(defender.Cover, Is.EqualTo(200f));
        }
    }
}
