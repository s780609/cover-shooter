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
    }

    /// <summary>用固定的小步長推進，模擬每秒 60 次更新。</summary>
    internal static class Steps
    {
        public const float Dt = 1f / 60f;

        public static int Count(float seconds) => (int)System.Math.Round(seconds / Dt);
    }
}
