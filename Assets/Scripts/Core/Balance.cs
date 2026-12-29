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
}
