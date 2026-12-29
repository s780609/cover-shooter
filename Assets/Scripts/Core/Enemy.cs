using System;
using System.Collections.Generic;

namespace CoverShooter.Core
{
    public enum EnemyKind { Rusher, Rifleman, Shield, Boss }

    public enum EnemyState { Advancing, Aiming, Guarding, Exposed, Attacking, Charging, Dead }

    /// <summary>已經射出、還沒命中玩家的攻擊。</summary>
    public class Shot
    {
        public int EnemyId;
        public float Damage;
        public float TimeToImpact;
        public float TravelSeconds;
    }

    /// <summary>
    /// 一般敵人。先走到定點，再依種類重複自己的攻擊循環。
    /// 衝鋒兵：固定間隔攻擊。槍兵：瞄準 → 開火 → 休息。盾兵：舉盾 → 露出 → 開火。
    /// </summary>
    public class Enemy
    {
        // 吸收逐幀累加的浮點誤差
        protected const float Epsilon = 1e-4f;

        private readonly EnemyBalance balance;
        private readonly float speed;
        private readonly float stopDepth;
        private float stateTime;

        public Enemy(int id, EnemyBalance b, float x)
            : this(id, (EnemyKind)Enum.Parse(typeof(EnemyKind), b.kind), b.health, b.speed, b.stopDepth, b.hitRadius, x)
        {
            balance = b;
            // 盾兵走路時就舉著盾
            if (Kind == EnemyKind.Shield)
                State = EnemyState.Guarding;
        }

        protected Enemy(int id, EnemyKind kind, float health, float speed, float stopDepth, float hitRadius, float x)
        {
            Id = id;
            Kind = kind;
            Health = MaxHealth = health;
            HitRadius = hitRadius;
            X = x;
            Depth = 1f;
            State = EnemyState.Advancing;
            this.speed = speed;
            this.stopDepth = stopDepth;
        }

        public int Id { get; }
        public EnemyKind Kind { get; }
        public EnemyState State { get; protected set; }
        public float X { get; }
        public float Depth { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth { get; }
        public float HitRadius { get; }
        /// <summary>槍兵瞄準進度 0..1，到 1 就開火；沒在瞄準時是 0。</summary>
        public float AimProgress => State == EnemyState.Aiming ? Math.Min(1f, stateTime / balance.aimSeconds) : 0f;
        public bool IsDead => State == EnemyState.Dead;

        protected bool HasArrived => Depth <= stopDepth;

        /// <summary>推進 dt 秒；要攻擊時把 Shot 加進 shots。</summary>
        public virtual void Tick(float dt, List<Shot> shots)
        {
            if (IsDead)
                return;

            if (!HasArrived)
            {
                Advance(dt);
                if (HasArrived)
                    BeginCycle();
                return;
            }

            stateTime += dt;
            switch (State)
            {
                case EnemyState.Aiming when IsStateOver(balance.aimSeconds):
                    Shoot(shots, balance.damage, balance.shotTravelSeconds);
                    ChangeState(EnemyState.Attacking);
                    break;
                case EnemyState.Attacking when Kind == EnemyKind.Rifleman && IsStateOver(balance.attackInterval - balance.aimSeconds):
                    ChangeState(EnemyState.Aiming);
                    break;
                case EnemyState.Attacking when Kind == EnemyKind.Rusher && IsStateOver(balance.attackInterval):
                    Shoot(shots, balance.damage, balance.shotTravelSeconds);
                    ChangeState(EnemyState.Attacking);
                    break;
                case EnemyState.Guarding when IsStateOver(balance.guardSeconds):
                    ChangeState(EnemyState.Exposed);
                    break;
                case EnemyState.Exposed when IsStateOver(balance.exposedSeconds):
                    Shoot(shots, balance.damage, balance.shotTravelSeconds);
                    ChangeState(EnemyState.Guarding);
                    break;
            }
        }

        /// <summary>受到攻擊，回傳實際扣掉的生命。aim 是準心的畫面座標，Boss 用來判斷弱點。</summary>
        public virtual float TakeDamage(float damage, float aimX, float aimY)
        {
            if (State == EnemyState.Guarding)
                damage *= balance.guardDamageMultiplier;
            return LoseHealth(damage);
        }

        protected void Advance(float dt)
        {
            Depth = Math.Max(stopDepth, Depth - speed * dt);
        }

        protected float LoseHealth(float damage)
        {
            float dealt = Math.Min(Health, damage);
            Health -= dealt;
            if (Health <= 0f)
                State = EnemyState.Dead;
            return dealt;
        }

        protected void Shoot(List<Shot> shots, float damage, float travelSeconds)
        {
            shots.Add(new Shot { EnemyId = Id, Damage = damage, TimeToImpact = travelSeconds, TravelSeconds = travelSeconds });
        }

        private void BeginCycle()
        {
            switch (Kind)
            {
                case EnemyKind.Rifleman:
                    ChangeState(EnemyState.Aiming);
                    break;
                case EnemyKind.Shield:
                    ChangeState(EnemyState.Guarding);
                    break;
                default:
                    ChangeState(EnemyState.Attacking);
                    break;
            }
        }

        private void ChangeState(EnemyState next)
        {
            State = next;
            stateTime = 0f;
        }

        private bool IsStateOver(float seconds) => stateTime >= seconds - Epsilon;
    }

    /// <summary>判斷準心打到誰：由近到遠，最多 1 + pierce 個。</summary>
    public static class HitScan
    {
        public static List<Enemy> Resolve(IReadOnlyList<Enemy> enemies, float aimX, float aimY, int pierce)
        {
            var hits = new List<Enemy>();
            foreach (Enemy enemy in enemies)
            {
                if (!enemy.IsDead && IsHit(enemy, aimX, aimY))
                    hits.Add(enemy);
            }

            // 深度相同時用 Id 排序，結果才固定
            hits.Sort((a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : a.Id.CompareTo(b.Id));
            int limit = 1 + pierce;
            if (hits.Count > limit)
                hits.RemoveRange(limit, hits.Count - limit);
            return hits;
        }

        private static bool IsHit(Enemy enemy, float aimX, float aimY)
        {
            ScreenPoint p = Projection.ToScreen(enemy.X, enemy.Depth);
            float dx = aimX - p.X;
            float dy = aimY - p.Y;
            float radius = enemy.HitRadius * p.Scale;
            return dx * dx + dy * dy <= radius * radius;
        }
    }
}
