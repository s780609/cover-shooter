using System;

namespace CoverShooter.Core
{
    /// <summary>探頭時連射，縮回時換彈。</summary>
    public class Weapon
    {
        // 吸收逐幀累加的浮點誤差，避免多射或少射一發
        private const float Epsilon = 1e-4f;

        // 強化會直接修改
        public float Damage;
        public float FireRate;
        public int MagazineSize;
        public float ReloadSeconds;
        public int Pierce;

        private float cooldown;
        private float reloadElapsed;

        public Weapon(WeaponBalance b)
        {
            Damage = b.damage;
            FireRate = b.fireRate;
            MagazineSize = b.magazineSize;
            ReloadSeconds = b.reloadSeconds;
            Pierce = b.pierce;
            Ammo = MagazineSize;
        }

        public int Ammo { get; private set; }
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading ? Math.Min(1f, reloadElapsed / ReloadSeconds) : 0f;

        /// <summary>推進 dt 秒，回傳這次發射幾發。</summary>
        public int Tick(float dt, bool peeking)
        {
            int fired = 0;
            if (peeking)
            {
                IsReloading = false;
                reloadElapsed = 0f;
                while (Ammo > 0 && cooldown < dt - Epsilon)
                {
                    Ammo--;
                    fired++;
                    cooldown += 1f / FireRate;
                }
            }
            else if (Ammo < MagazineSize)
            {
                IsReloading = true;
                reloadElapsed += dt;
                if (reloadElapsed >= ReloadSeconds - Epsilon)
                {
                    Ammo = MagazineSize;
                    IsReloading = false;
                    reloadElapsed = 0f;
                }
            }

            cooldown = Math.Max(cooldown - dt, -Epsilon);
            return fired;
        }
    }
}
