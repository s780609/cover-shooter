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
}
