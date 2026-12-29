using System;
using System.Collections.Generic;
using System.Linq;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class UpgradeTests
    {
        private UpgradeBalance balance;
        private Weapon weapon;
        private Defender defender;

        [SetUp]
        public void SetUp()
        {
            balance = TestBalance.Upgrades();
            weapon = new Weapon(TestBalance.Weapon());
            defender = new Defender(TestBalance.Defender());
        }

        /// <summary>多抽幾次，收集所有出現過的強化。</summary>
        private HashSet<string> SeenOffers()
        {
            var seen = new HashSet<string>();
            var random = new Random(1);
            for (int i = 0; i < 200; i++)
            {
                List<UpgradeOption> offers = Upgrades.CreateOffers(balance, weapon, defender, random);
                Assert.That(offers.Select(o => o.Id).Distinct().Count(), Is.EqualTo(3), "固定三個、不重複");
                Assert.That(offers.All(o => !string.IsNullOrEmpty(o.Title) && !string.IsNullOrEmpty(o.Description)), Is.True);
                seen.UnionWith(offers.Select(o => o.Id));
            }
            return seen;
        }

        private void Apply(string id) => Upgrades.Apply(id, balance, weapon, defender);

        [Test]
        public void DamagedPlayer_CanBeOfferedEverything()
        {
            defender.TakeHit(10f, true);
            defender.TakeHit(10f, false);

            Assert.That(SeenOffers(), Is.EquivalentTo(new[] { "damage", "fireRate", "magazine", "reload", "pierce", "repair", "heal" }));
        }

        [Test]
        public void FullCoverAndHealth_RepairAndHealNotOffered()
        {
            Assert.That(SeenOffers(), Is.EquivalentTo(new[] { "damage", "fireRate", "magazine", "reload", "pierce" }));
        }

        [Test]
        public void MaxedUpgrades_AreNotOffered()
        {
            weapon.Pierce = 2;
            weapon.ReloadSeconds = 0.4f;

            Assert.That(SeenOffers(), Is.EquivalentTo(new[] { "damage", "fireRate", "magazine" }));
        }

        [Test]
        public void Apply_ChangesWeapon()
        {
            Apply("damage");
            Apply("fireRate");
            Apply("magazine");
            Apply("reload");
            Apply("pierce");

            Assert.That(weapon.Damage, Is.EqualTo(12.5f).Within(1e-4f));
            Assert.That(weapon.FireRate, Is.EqualTo(9.6f).Within(1e-4f));
            Assert.That(weapon.MagazineSize, Is.EqualTo(32));
            Assert.That(weapon.ReloadSeconds, Is.EqualTo(0.96f).Within(1e-4f));
            Assert.That(weapon.Pierce, Is.EqualTo(1));
        }

        [Test]
        public void Apply_RespectsLimits()
        {
            for (int i = 0; i < 10; i++)
            {
                Apply("reload");
                Apply("pierce");
            }

            Assert.That(weapon.ReloadSeconds, Is.EqualTo(0.4f).Within(1e-4f));
            Assert.That(weapon.Pierce, Is.EqualTo(2));
        }

        [Test]
        public void Apply_RepairsAndHeals()
        {
            defender.TakeHit(150f, false);
            defender.TakeHit(60f, true);

            Apply("repair");
            Apply("heal");

            Assert.That(defender.Cover, Is.EqualTo(150f));
            Assert.That(defender.Health, Is.EqualTo(80f));
        }
    }
}
