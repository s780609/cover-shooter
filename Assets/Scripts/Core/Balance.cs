using System;

namespace CoverShooter.Core
{
    // 全部是 [Serializable] class + public 欄位，欄位名稱等於 balance.json 的鍵。
    // Unity 用 JsonUtility 讀，測試用 System.Text.Json（IncludeFields = true）。

    [Serializable]
    public class Balance
    {
        public WeaponBalance weapon;
        public DefenderBalance defender;
        public EnemyBalance[] enemies;
        public BossBalance boss;
        public UpgradeBalance upgrades;
        public WaveBalance[] waves;
        /// <summary>敵人出場的橫向範圍：-spawnHalfWidth 到 spawnHalfWidth。</summary>
        public float spawnHalfWidth;
        public EffectsBalance effects;
        public ControlsBalance controls;
    }

    [Serializable]
    public class WeaponBalance
    {
        public float damage;
        public float fireRate;
        public int magazineSize;
        public float reloadSeconds;
        public int pierce;
    }

    [Serializable]
    public class DefenderBalance
    {
        public float maxHealth;
        public float maxCover;
    }

    [Serializable]
    public class EnemyBalance
    {
        /// <summary>EnemyKind 的名稱。用字串是因為 JsonUtility 的 enum 只能寫數字。</summary>
        public string kind;
        public float health;
        public float speed;
        public float stopDepth;
        public float hitRadius;
        public float damage;
        public float attackInterval;
        public float shotTravelSeconds;
        /// <summary>槍兵：開火前瞄準多久（包含在 attackInterval 內）。</summary>
        public float aimSeconds;
        /// <summary>盾兵：舉盾多久。</summary>
        public float guardSeconds;
        /// <summary>盾兵：放下盾牌到開火之間露出多久。</summary>
        public float exposedSeconds;
        /// <summary>盾兵：舉盾時承受傷害的比例。</summary>
        public float guardDamageMultiplier;
    }

    [Serializable]
    public class BossBalance
    {
        public float health;
        public float speed;
        public float stopDepth;
        public float hitRadius;
        public float shotDamage;
        public float shotInterval;
        public float shotTravelSeconds;
        /// <summary>兩次蓄力「開始」之間的秒數。</summary>
        public float chargeInterval;
        public float chargeSeconds;
        /// <summary>弱點相對身體中心的位置，和身體一起依遠近縮放。</summary>
        public float weakPointOffsetX;
        public float weakPointOffsetY;
        public float weakPointRadius;
        public float weakPointDamageMultiplier;
        /// <summary>蓄力期間對弱點造成多少傷害才能打斷。</summary>
        public float breakDamage;
        /// <summary>被打斷後多久不攻擊。</summary>
        public float stunSeconds;
        public float ultimateDamage;
        public float ultimateTravelSeconds;
    }

    [Serializable]
    public class UpgradeBalance
    {
        public float damageMultiplier;
        public float fireRateMultiplier;
        public int magazineBonus;
        public float reloadMultiplier;
        public float minReloadSeconds;
        public int pierceBonus;
        public int maxPierce;
        public float repairAmount;
        public float healAmount;
    }

    [Serializable]
    public class WaveBalance
    {
        public float spawnInterval;
        /// <summary>Boss 波：Boss 立刻出場，groups 變成每隔 spawnInterval 補一個、直到 Boss 倒下。</summary>
        public bool boss;
        /// <summary>同一波的不同種類會平均交錯出場。</summary>
        public WaveGroup[] groups;
    }

    [Serializable]
    public class WaveGroup
    {
        public string kind;
        public int count;
    }

    /// <summary>手感用的數值，不影響規則。震動設 0 就關閉。</summary>
    [Serializable]
    public class EffectsBalance
    {
        public float playerHitShake;
        public float coverBreakShake;
        public float bossBreakShake;
        public float shakeSeconds;
        /// <summary>打斷 Boss 時完全停頓多久。</summary>
        public float hitStopSeconds;
        public float slowMotionSeconds;
        public float slowMotionScale;
        /// <summary>每一波最後一擊的慢動作持續多久（真實秒數）、慢到幾倍。</summary>
        public float finisherSeconds;
        public float finisherScale;
    }

    [Serializable]
    public class ControlsBalance
    {
        /// <summary>觸控時，手指拖 1 單位準星移動幾單位。</summary>
        public float touchAimSpeed;
    }
}
