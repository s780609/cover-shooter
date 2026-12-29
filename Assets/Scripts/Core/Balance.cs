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
}
