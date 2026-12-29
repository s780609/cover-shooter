using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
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
        public void NoField_IsMissing()
        {
            // 刪掉的欄位會悄悄變成 0
            using JsonDocument json = JsonDocument.Parse(TestBalance.FileText());
            var missing = new List<string>();
            CollectMissing(typeof(Balance), json.RootElement, "", missing);

            Assert.That(missing, Is.Empty);
        }

        private static void CollectMissing(System.Type type, JsonElement element, string path, List<string> missing)
        {
            // 只有某些敵人或 Boss 波才需要的欄位
            var optional = new List<string> { "boss" };
            if (type == typeof(EnemyBalance))
            {
                string kind = element.GetProperty("kind").GetString();
                if (kind != nameof(EnemyKind.Rifleman))
                    optional.Add("aimSeconds");
                if (kind == nameof(EnemyKind.Shield))
                    optional.Add("attackInterval");
                else
                    optional.AddRange(new[] { "guardSeconds", "exposedSeconds", "guardDamageMultiplier" });
            }

            foreach (System.Reflection.FieldInfo field in type.GetFields())
            {
                string name = path + field.Name;
                if (!element.TryGetProperty(field.Name, out JsonElement value))
                {
                    if (type == typeof(Balance) || !optional.Contains(field.Name))
                        missing.Add(name);
                }
                else if (value.ValueKind == JsonValueKind.Object)
                {
                    CollectMissing(field.FieldType, value, name + ".", missing);
                }
                else if (value.ValueKind == JsonValueKind.Array)
                {
                    int index = 0;
                    foreach (JsonElement item in value.EnumerateArray())
                        CollectMissing(field.FieldType.GetElementType(), item, $"{name}[{index++}].", missing);
                }
            }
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
                float cycle = e.kind == nameof(EnemyKind.Shield) ? e.guardSeconds + e.exposedSeconds : e.attackInterval;
                Assert.That(cycle, Is.Positive, e.kind);
            }
            Assert.That(b.boss.health, Is.Positive);
            Assert.That(b.boss.speed, Is.Positive);
            Assert.That(b.boss.chargeSeconds, Is.Positive);
            Assert.That(b.boss.chargeInterval, Is.GreaterThan(b.boss.chargeSeconds + b.boss.stunSeconds));
            Assert.That(b.boss.shotInterval, Is.Positive);
            Assert.That(b.boss.breakDamage, Is.Positive);
            Assert.That(b.upgrades.minReloadSeconds, Is.Positive);
            Assert.That(b.waves.All(w => w.spawnInterval > 0f), Is.True);
            Assert.That(b.waves.All(w => w.groups.All(g => g.count > 0)), Is.True);
            Assert.That(b.waves.Last().boss, Is.True, "最後一波要是 Boss");
            Assert.That(b.effects.slowMotionScale, Is.InRange(0f, 1f));
            Assert.That(b.effects.finisherSeconds, Is.InRange(0.2f, 2f), "最後一擊的慢動作太短看不出來，太長會拖");
            Assert.That(b.effects.finisherScale, Is.InRange(0.05f, 1f));
            Assert.That(b.controls.touchAimSpeed, Is.InRange(0.5f, 4f));
        }
    }
}
