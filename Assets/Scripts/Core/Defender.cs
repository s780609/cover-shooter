using System;

namespace CoverShooter.Core
{
    /// <summary>玩家的生命與掩體。</summary>
    public class Defender
    {
        public Defender(DefenderBalance b)
        {
            MaxHealth = Health = b.maxHealth;
            MaxCover = Cover = b.maxCover;
        }

        public float Health { get; private set; }
        public float MaxHealth { get; }
        public float Cover { get; private set; }
        public float MaxCover { get; }
        public bool IsDead => Health <= 0f;

        /// <summary>探頭時打到角色；縮回時先扣掩體，擋不住的部分才扣生命。</summary>
        public void TakeHit(float damage, bool peeking)
        {
            if (!peeking)
            {
                float absorbed = Math.Min(Cover, damage);
                Cover -= absorbed;
                damage -= absorbed;
            }
            Health = Math.Max(0f, Health - damage);
        }

        public void RepairCover(float amount) => Cover = Math.Min(MaxCover, Cover + amount);

        public void Heal(float amount) => Health = Math.Min(MaxHealth, Health + amount);
    }
}
