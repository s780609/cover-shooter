using System;
using System.Collections.Generic;
using System.Linq;
using CoverShooter.Core;

namespace CoverShooter.Tests
{
    internal sealed class RunResult
    {
        public bool Won;
        public int WaveReached;
        public float Seconds;
        public float Health;
        public float Cover;
    }

    /// <summary>自動試玩的玩家。準心移動速度有上限，避免數值調成只有機器人玩得贏。</summary>
    internal abstract class Bot
    {
        private const float TimeLimit = 1200f;

        private readonly float aimSpeed;
        private float aimX;
        private float aimY;

        protected Bot(float aimSpeed = 14f)
        {
            this.aimSpeed = aimSpeed;
        }

        protected GameSession Session { get; private set; }

        protected abstract bool WantsToPeek();

        protected abstract Enemy PickTarget();

        public RunResult Play(int seed, Balance balance = null)
        {
            Session = new GameSession(balance ?? TestBalance.FromFile(), seed);
            Session.Start();
            float seconds = 0f;
            bool newWave = true;

            while (seconds < TimeLimit)
            {
                if (Session.Phase == SessionPhase.Won || Session.Phase == SessionPhase.Lost)
                    break;
                if (Session.Phase == SessionPhase.ChoosingUpgrade)
                {
                    Session.ChooseUpgrade(PickUpgrade(Session.Offers));
                    newWave = true;
                }

                MoveAim(PickTarget());
                // 每波開頭放開一幀，否則遊戲不會讓它探頭
                bool held = !newWave && WantsToPeek();
                newWave = false;
                Session.Tick(Steps.Dt, new PlayerInput { Held = held, AimX = aimX, AimY = aimY });
                Session.DrainEvents();
                seconds += Steps.Dt;
            }

            return new RunResult
            {
                Won = Session.Phase == SessionPhase.Won,
                WaveReached = Session.WaveNumber,
                Seconds = seconds,
                Health = Session.Defender.Health,
                Cover = Session.Defender.Cover,
            };
        }

        protected Enemy Nearest(Func<Enemy, bool> filter = null) =>
            Session.Enemies.Where(e => filter == null || filter(e)).OrderBy(e => e.Depth).ThenBy(e => e.Id).FirstOrDefault();

        private int PickUpgrade(IReadOnlyList<UpgradeOption> offers)
        {
            var priority = new List<string> { "damage", "fireRate", "magazine", "pierce", "reload", "repair", "heal" };
            if (Session.Defender.Cover < Session.Defender.MaxCover * 0.5f)
                priority.Insert(0, "repair");
            if (Session.Defender.Health < Session.Defender.MaxHealth * 0.5f)
                priority.Insert(0, "heal");
            string best = priority.First(id => offers.Any(o => o.Id == id));
            return offers.ToList().FindIndex(o => o.Id == best);
        }

        private void MoveAim(Enemy target)
        {
            if (target == null)
                return;
            ScreenPoint p = target is Boss boss && boss.State == EnemyState.Charging
                ? boss.WeakPoint
                : Projection.ToScreen(target.X, target.Depth);
            float dx = p.X - aimX;
            float dy = p.Y - aimY;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float step = aimSpeed * Steps.Dt;
            float t = distance <= step ? 1f : step / distance;
            aimX += dx * t;
            aimY += dy * t;
        }
    }

    /// <summary>永遠按住，瞄準最近的敵人。</summary>
    internal sealed class HoldingBot : Bot
    {
        protected override bool WantsToPeek() => true;

        protected override Enemy PickTarget() => Nearest();
    }

    /// <summary>
    /// 打空彈匣或攻擊快命中時縮回，換完彈再探頭；Boss 蓄力時優先打弱點。
    /// dodgeChance 是每次攻擊成功閃掉的機率：1 是反應完美，0 是完全不閃、只在換彈時縮回。
    /// </summary>
    internal sealed class PeekAndDuckBot : Bot
    {
        private const float DodgeSeconds = 0.25f;

        private readonly float dodgeChance;
        private readonly Random reaction = new Random(12345);
        private readonly Dictionary<Shot, bool> dodges = new Dictionary<Shot, bool>();
        private bool reloading;

        public PeekAndDuckBot(float dodgeChance = 1f, float aimSpeed = 14f) : base(aimSpeed)
        {
            this.dodgeChance = dodgeChance;
        }

        protected override bool WantsToPeek()
        {
            if (Session.Weapon.Ammo == 0)
                reloading = true;
            else if (!Session.Weapon.IsReloading)
                reloading = false;
            return !reloading && !Session.IncomingShots.Any(s => s.TimeToImpact <= DodgeSeconds && Dodges(s));
        }

        protected override Enemy PickTarget()
        {
            Enemy boss = Session.Enemies.FirstOrDefault(e => e.Kind == EnemyKind.Boss);
            if (boss != null && boss.State == EnemyState.Charging)
                return boss;
            return Nearest(e => e.State != EnemyState.Guarding) ?? Nearest();
        }

        private bool Dodges(Shot shot)
        {
            if (!dodges.TryGetValue(shot, out bool dodge))
                dodges[shot] = dodge = reaction.NextDouble() < dodgeChance;
            return dodge;
        }
    }
}
