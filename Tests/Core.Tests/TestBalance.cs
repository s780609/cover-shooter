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
    }

    /// <summary>用固定的小步長推進，模擬每秒 60 次更新。</summary>
    internal static class Steps
    {
        public const float Dt = 1f / 60f;

        public static int Count(float seconds) => (int)System.Math.Round(seconds / Dt);
    }
}
