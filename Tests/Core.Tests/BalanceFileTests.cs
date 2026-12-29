using System.Linq;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    /// <summary>balance.json 會在 GitHub 網頁上直接改，這裡擋住打錯字或會讓遊戲壞掉的數值。</summary>
    public class BalanceFileTests
    {
        [Test]
        public void EveryWave_UsesKnownEnemies()
        {
            Balance balance = TestBalance.FromFile();
            string[] known = balance.enemies.Select(e => e.kind).ToArray();

            Assert.That(known, Is.Unique);
            foreach (string kind in known)
                Assert.That(System.Enum.TryParse(kind, out EnemyKind _), Is.True, $"程式裡沒有 {kind} 這種敵人");
            foreach (WaveGroup group in balance.waves.SelectMany(w => w.groups))
                Assert.That(known, Has.Member(group.kind));
        }

        [Test]
        public void Values_ThatWouldBreakTheGame_AreRejected()
        {
            Balance b = TestBalance.FromFile();

            Assert.That(b.weapon.damage, Is.Positive);
            Assert.That(b.weapon.fireRate, Is.Positive);
            Assert.That(b.weapon.magazineSize, Is.Positive);
            Assert.That(b.weapon.reloadSeconds, Is.Positive);
            Assert.That(b.defender.maxHealth, Is.Positive);
            foreach (EnemyBalance e in b.enemies)
            {
                Assert.That(e.health, Is.Positive, e.kind);
                Assert.That(e.speed, Is.Positive, e.kind);
                Assert.That(e.hitRadius, Is.Positive, e.kind);
                Assert.That(e.stopDepth, Is.InRange(0f, 1f), e.kind);
            }
            Assert.That(b.boss.health, Is.Positive);
            Assert.That(b.boss.speed, Is.Positive);
            Assert.That(b.boss.chargeSeconds, Is.Positive);
            Assert.That(b.boss.chargeInterval, Is.GreaterThan(b.boss.chargeSeconds + b.boss.stunSeconds));
            Assert.That(b.upgrades.minReloadSeconds, Is.Positive);
            Assert.That(b.waves.All(w => w.spawnInterval > 0f), Is.True);
            Assert.That(b.waves.All(w => w.groups.All(g => g.count > 0)), Is.True);
            Assert.That(b.waves.Last().boss, Is.True, "最後一波要是 Boss");
            Assert.That(b.effects.slowMotionScale, Is.InRange(0f, 1f));
        }
    }
}
