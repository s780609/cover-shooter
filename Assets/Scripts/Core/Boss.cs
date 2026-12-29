using System;
using System.Collections.Generic;

namespace CoverShooter.Core
{
    /// <summary>
    /// 平時定時射擊，固定週期蓄力大招。蓄力時露出弱點，對弱點累積足夠傷害就能打斷。
    /// </summary>
    public class Boss : Enemy
    {
        private readonly BossBalance balance;
        private float shotTime;
        private float cycleTime;
        private float chargeTime;
        private float stunTime;
        private float breakDamage;

        public Boss(int id, BossBalance b, float x)
            : base(id, EnemyKind.Boss, b.health, b.speed, b.stopDepth, b.hitRadius, x)
        {
            balance = b;
        }

        /// <summary>蓄力進度 0..1，沒在蓄力時是 0。</summary>
        public float ChargeProgress => State == EnemyState.Charging ? Math.Min(1f, chargeTime / balance.chargeSeconds) : 0f;

        /// <summary>還差多少弱點傷害才能打斷。</summary>
        public float BreakRemaining => Math.Max(0f, balance.breakDamage - breakDamage);

        /// <summary>打斷進度剩餘比例 1..0，給血條用。</summary>
        public float BreakRatio => BreakRemaining / balance.breakDamage;

        /// <summary>弱點的畫面位置，只有 Charging 時有效。</summary>
        public ScreenPoint WeakPoint
        {
            get
            {
                ScreenPoint p = Projection.ToScreen(X, Depth);
                p.X += balance.weakPointOffsetX * p.Scale;
                p.Y += balance.weakPointOffsetY * p.Scale;
                return p;
            }
        }

        /// <summary>上次 Tick 之後剛被打斷。</summary>
        public bool WasInterrupted { get; private set; }

        public override void Tick(float dt, List<Shot> shots)
        {
            WasInterrupted = false;
            if (IsDead)
                return;

            if (!HasArrived)
            {
                Advance(dt);
                if (HasArrived)
                    State = EnemyState.Attacking;
                return;
            }

            cycleTime += dt;
            switch (State)
            {
                case EnemyState.Attacking:
                    TickAttacking(dt, shots);
                    break;
                case EnemyState.Charging:
                    chargeTime += dt;
                    if (chargeTime >= balance.chargeSeconds - Epsilon)
                    {
                        Shoot(shots, balance.ultimateDamage, balance.ultimateTravelSeconds);
                        BeginAttacking();
                    }
                    break;
                case EnemyState.Exposed:
                    stunTime += dt;
                    if (stunTime >= balance.stunSeconds - Epsilon)
                        BeginAttacking();
                    break;
            }
        }

        public override float TakeDamage(float damage, float aimX, float aimY)
        {
            if (State != EnemyState.Charging || !IsOnWeakPoint(aimX, aimY))
                return LoseHealth(damage);

            float dealt = LoseHealth(damage * balance.weakPointDamageMultiplier);
            breakDamage += dealt;
            if (!IsDead && BreakRemaining <= 0f)
            {
                State = EnemyState.Exposed;
                stunTime = 0f;
                WasInterrupted = true;
            }
            return dealt;
        }

        private void TickAttacking(float dt, List<Shot> shots)
        {
            if (cycleTime >= balance.chargeInterval - Epsilon)
            {
                State = EnemyState.Charging;
                cycleTime = 0f;
                chargeTime = 0f;
                breakDamage = 0f;
                return;
            }

            shotTime += dt;
            if (shotTime >= balance.shotInterval - Epsilon)
            {
                shotTime = 0f;
                Shoot(shots, balance.shotDamage, balance.shotTravelSeconds);
            }
        }

        private void BeginAttacking()
        {
            State = EnemyState.Attacking;
            shotTime = 0f;
        }

        private bool IsOnWeakPoint(float aimX, float aimY)
        {
            ScreenPoint p = WeakPoint;
            float dx = aimX - p.X;
            float dy = aimY - p.Y;
            float radius = balance.weakPointRadius * p.Scale;
            return dx * dx + dy * dy <= radius * radius;
        }
    }
}
