using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class WeaponTests
    {
        private static int Run(Weapon weapon, float seconds, bool peeking)
        {
            int fired = 0;
            for (int i = 0; i < Steps.Count(seconds); i++)
                fired += weapon.Tick(Steps.Dt, peeking);
            return fired;
        }

        [Test]
        public void Peeking_FiresAtFireRate()
        {
            var weapon = new Weapon(TestBalance.Weapon());

            Assert.That(Run(weapon, 1f, true), Is.EqualTo(8));
            Assert.That(weapon.Ammo, Is.EqualTo(16));
        }

        [Test]
        public void EmptyMagazine_WhilePeeking_NeverReloads()
        {
            var weapon = new Weapon(TestBalance.Weapon());
            Run(weapon, 4f, true);
            Assert.That(weapon.Ammo, Is.EqualTo(0));

            Assert.That(Run(weapon, 5f, true), Is.EqualTo(0));
            Assert.That(weapon.Ammo, Is.EqualTo(0));
            Assert.That(weapon.IsReloading, Is.False);
        }

        [Test]
        public void Ducking_ReloadsToFull()
        {
            var weapon = new Weapon(TestBalance.Weapon());
            Run(weapon, 1f, true);

            Run(weapon, 1.1f, false);
            Assert.That(weapon.IsReloading, Is.True);
            Assert.That(weapon.Ammo, Is.EqualTo(16));

            Run(weapon, 0.1f, false);
            Assert.That(weapon.IsReloading, Is.False);
            Assert.That(weapon.Ammo, Is.EqualTo(24));
        }

        [Test]
        public void PeekingMidReload_CancelsReload()
        {
            var weapon = new Weapon(TestBalance.Weapon());
            Run(weapon, 4f, true);

            Run(weapon, 0.6f, false);
            Assert.That(weapon.ReloadProgress, Is.EqualTo(0.5f).Within(0.01f));
            weapon.Tick(Steps.Dt, true);
            Assert.That(weapon.Ammo, Is.EqualTo(0));
            Assert.That(weapon.IsReloading, Is.False);
            Assert.That(weapon.ReloadProgress, Is.EqualTo(0f));

            Run(weapon, 0.7f, false);
            Assert.That(weapon.Ammo, Is.EqualTo(0), "上次的進度不能累積");
            Run(weapon, 0.5f, false);
            Assert.That(weapon.Ammo, Is.EqualTo(24));
        }

        [Test]
        public void FullMagazine_DoesNotReload()
        {
            var weapon = new Weapon(TestBalance.Weapon());

            weapon.Tick(Steps.Dt, false);

            Assert.That(weapon.IsReloading, Is.False);
            Assert.That(weapon.ReloadProgress, Is.EqualTo(0f));
        }

        [Test]
        public void TappingRapidly_DoesNotExceedFireRate()
        {
            var weapon = new Weapon(TestBalance.Weapon());
            int fired = 0;

            for (int i = 0; i < Steps.Count(1f); i++)
                fired += weapon.Tick(Steps.Dt, i % 2 == 0);

            Assert.That(fired, Is.LessThanOrEqualTo(8));
        }
    }
}
