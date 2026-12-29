using CoverShooter.Core;

namespace CoverShooter.Tests
{
    /// <summary>
    /// 測試規則用的固定數值（計畫裡的起始值）。
    /// 刻意不讀 balance.json：調整平衡時，規則測試不該跟著壞。
    /// </summary>
    internal static class TestBalance
    {
        public static WeaponBalance Weapon() => new WeaponBalance
        {
            damage = 10f, fireRate = 8f, magazineSize = 24, reloadSeconds = 1.2f, pierce = 0,
        };

        public static DefenderBalance Defender() => new DefenderBalance { maxHealth = 100f, maxCover = 200f };

        public static EnemyBalance Rusher() => new EnemyBalance
        {
            kind = "Rusher", health = 30f, speed = 0.12f, stopDepth = 0f, hitRadius = 0.7f,
            damage = 8f, attackInterval = 1f, shotTravelSeconds = 0f,
        };

        public static EnemyBalance Rifleman() => new EnemyBalance
        {
            kind = "Rifleman", health = 40f, speed = 0.15f, stopDepth = 0.6f, hitRadius = 0.7f,
            damage = 8f, attackInterval = 2.5f, aimSeconds = 1.2f, shotTravelSeconds = 0.5f,
        };

        public static EnemyBalance Shield() => new EnemyBalance
        {
            kind = "Shield", health = 80f, speed = 0.08f, stopDepth = 0.45f, hitRadius = 0.7f,
            damage = 12f, guardSeconds = 3f, exposedSeconds = 1.2f, guardDamageMultiplier = 0.1f,
            shotTravelSeconds = 0.5f,
        };

        public static BossBalance Boss() => new BossBalance
        {
            health = 1500f, speed = 0.15f, stopDepth = 0.5f, hitRadius = 2f,
            shotDamage = 10f, shotInterval = 1.5f, shotTravelSeconds = 0.5f,
            chargeInterval = 12f, chargeSeconds = 4f,
            weakPointOffsetX = 0f, weakPointOffsetY = 1f, weakPointRadius = 0.6f, weakPointDamageMultiplier = 2f,
            breakDamage = 150f, stunSeconds = 2f, ultimateDamage = 150f, ultimateTravelSeconds = 0.3f,
        };

        public static UpgradeBalance Upgrades() => new UpgradeBalance
        {
            damageMultiplier = 1.25f, fireRateMultiplier = 1.2f, magazineBonus = 8,
            reloadMultiplier = 0.8f, minReloadSeconds = 0.4f, pierceBonus = 1, maxPierce = 2,
            repairAmount = 100f, healAmount = 40f,
        };

        /// <summary>整局流程測試用：每波只有一個衝鋒兵，第 5 波是 Boss。</summary>
        public static Balance Session()
        {
            var waves = new WaveBalance[5];
            for (int i = 0; i < 5; i++)
                waves[i] = Wave(2.5f, i == 4, Group("Rusher", 1));
            waves[4].spawnInterval = 10f;
            return new Balance
            {
                weapon = Weapon(), defender = Defender(), boss = Boss(), upgrades = Upgrades(), waves = waves,
                enemies = new[] { Rusher(), Rifleman(), Shield() },
                spawnHalfWidth = 5f,
            };
        }

        public static WaveBalance Wave(float interval, bool boss, params WaveGroup[] groups) =>
            new WaveBalance { spawnInterval = interval, boss = boss, groups = groups };

        public static WaveGroup Group(string kind, int count) => new WaveGroup { kind = kind, count = count };

        /// <summary>讀遊戲實際使用的 balance.json。</summary>
        public static string FileText() =>
            System.IO.File.ReadAllText(System.IO.Path.Combine(System.AppContext.BaseDirectory, "balance.json"));

        public static Balance FromFile()
        {
            var options = new System.Text.Json.JsonSerializerOptions
            {
                IncludeFields = true,
                UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
            };
            return System.Text.Json.JsonSerializer.Deserialize<Balance>(FileText(), options);
        }
    }

    /// <summary>用固定的小步長推進，模擬每秒 60 次更新。</summary>
    internal static class Steps
    {
        public const float Dt = 1f / 60f;

        public static int Count(float seconds) => (int)System.Math.Round(seconds / Dt);
    }
}
