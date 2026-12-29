using System;
using System.Collections.Generic;

namespace CoverShooter.Core
{
    public enum SessionPhase { Ready, Fighting, ChoosingUpgrade, Won, Lost }

    public struct PlayerInput
    {
        public bool Held;
        public float AimX;
        public float AimY;
    }

    public enum GameEventType
    {
        ShotFired, EnemyHit, EnemyBlocked, EnemyDied, PlayerHit, CoverHit,
        CoverBroken, ReloadStarted, ReloadFinished, WaveStarted, WaveCleared,
        BossCharging, BossInterrupted, Won, Lost,
    }

    /// <summary>給畫面和音效用的通知，不影響規則。</summary>
    public struct GameEvent
    {
        public GameEventType Type;
        public int EnemyId;
        public float X;
        public float Y;
        public float Amount;
    }

    /// <summary>一局遊戲的完整規則：出兵、射擊、受擊、強化與勝負。</summary>
    public class GameSession
    {
        // 分頁切回來時 deltaTime 會很大，限制單次最多推進多久，避免瞬間被打死
        private const float MaxDelta = 0.1f;
        private const float MaxStep = 1f / 60f;
        private const float Epsilon = 1e-5f;

        private readonly Balance balance;
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<Shot> incoming = new List<Shot>();
        private readonly List<UpgradeOption> offers = new List<UpgradeOption>();
        private readonly List<string> spawnOrder = new List<string>();
        private List<GameEvent> events = new List<GameEvent>();
        private Random random;
        private int nextEnemyId;
        private int spawnedCount;
        private float timeToSpawn;
        private float lastSpawnX;
        private bool mustRelease;

        public GameSession(Balance balance, int seed)
        {
            this.balance = balance;
            Reset(seed);
        }

        public SessionPhase Phase { get; private set; }
        /// <summary>第幾波，從 1 開始。</summary>
        public int WaveNumber { get; private set; }
        public int WaveCount => balance.waves.Length;
        public Weapon Weapon { get; private set; }
        public Defender Defender { get; private set; }
        public bool IsPeeking { get; private set; }
        public IReadOnlyList<Enemy> Enemies => enemies;
        public IReadOnlyList<Shot> IncomingShots => incoming;
        public IReadOnlyList<UpgradeOption> Offers => offers;

        private WaveBalance Wave => balance.waves[WaveNumber - 1];

        public void Start()
        {
            if (Phase == SessionPhase.Ready)
                BeginWave(1);
        }

        public void Restart(int seed)
        {
            Reset(seed);
            Start();
        }

        public void Tick(float dt, PlayerInput input)
        {
            float remaining = Math.Min(dt, MaxDelta);
            while (remaining > Epsilon && Phase == SessionPhase.Fighting)
            {
                float step = Math.Min(remaining, MaxStep);
                Step(step, input);
                remaining -= step;
            }
        }

        public void ChooseUpgrade(int index)
        {
            if (Phase != SessionPhase.ChoosingUpgrade || index < 0 || index >= offers.Count)
                return;
            Upgrades.Apply(offers[index].Id, balance.upgrades, Weapon, Defender);
            offers.Clear();
            BeginWave(WaveNumber + 1);
        }

        /// <summary>取出上次呼叫之後發生的所有事件。</summary>
        public List<GameEvent> DrainEvents()
        {
            List<GameEvent> drained = events;
            events = new List<GameEvent>();
            return drained;
        }

        private void Reset(int seed)
        {
            random = new Random(seed);
            Weapon = new Weapon(balance.weapon);
            Defender = new Defender(balance.defender);
            Phase = SessionPhase.Ready;
            WaveNumber = 0;
            nextEnemyId = 1;
            lastSpawnX = 0f;
            IsPeeking = false;
            enemies.Clear();
            incoming.Clear();
            offers.Clear();
            events.Clear();
        }

        private void BeginWave(int number)
        {
            WaveNumber = number;
            Phase = SessionPhase.Fighting;
            // 手指可能從上一個畫面就一直按著，要先放開一次才能探頭
            mustRelease = true;
            spawnedCount = 0;
            BuildSpawnOrder();
            timeToSpawn = 0f;
            Emit(GameEventType.WaveStarted, amount: number);
            if (Wave.boss)
            {
                enemies.Add(new Boss(nextEnemyId++, balance.boss, 0f));
                timeToSpawn = Wave.spawnInterval;
            }
        }

        private void Step(float dt, PlayerInput input)
        {
            if (!input.Held)
                mustRelease = false;
            IsPeeking = input.Held && !mustRelease;

            Spawn(dt);
            TickWeapon(dt, input);
            if (CheckWaveCleared())
                return;
            TickIncoming(dt);
            TickEnemies(dt);
            if (Defender.IsDead)
                Finish(SessionPhase.Lost, GameEventType.Lost);
        }

        /// <summary>把不同種類平均交錯：每次挑「已出場比例」最低的種類。</summary>
        private void BuildSpawnOrder()
        {
            spawnOrder.Clear();
            WaveGroup[] groups = Wave.groups;
            var used = new int[groups.Length];
            int total = 0;
            foreach (WaveGroup group in groups)
                total += group.count;

            while (spawnOrder.Count < total)
            {
                int best = -1;
                float bestRatio = float.MaxValue;
                for (int i = 0; i < groups.Length; i++)
                {
                    if (used[i] >= groups[i].count)
                        continue;
                    float ratio = (used[i] + 0.5f) / groups[i].count;
                    if (ratio < bestRatio)
                    {
                        best = i;
                        bestRatio = ratio;
                    }
                }
                used[best]++;
                spawnOrder.Add(groups[best].kind);
            }
        }

        private void Spawn(float dt)
        {
            if (spawnOrder.Count == 0 || (!Wave.boss && spawnedCount >= spawnOrder.Count))
                return;

            timeToSpawn -= dt;
            // timeToSpawn 為 0 代表這一步就要出場
            if (timeToSpawn > Epsilon)
                return;

            timeToSpawn += Wave.spawnInterval;
            string kind = spawnOrder[spawnedCount % spawnOrder.Count];
            spawnedCount++;
            enemies.Add(new Enemy(nextEnemyId++, FindEnemy(kind), NextSpawnX()));
        }

        private EnemyBalance FindEnemy(string kind)
        {
            foreach (EnemyBalance enemy in balance.enemies)
            {
                if (enemy.kind == kind)
                    return enemy;
            }
            throw new InvalidOperationException($"balance.json 的 enemies 沒有 {kind}");
        }

        /// <summary>隨機位置，但至少離上一個敵人四分之一個場寬，避免疊在一起。</summary>
        private float NextSpawnX()
        {
            float width = balance.spawnHalfWidth * 2f;
            float offset = width * (0.25f + 0.5f * (float)random.NextDouble());
            float x = lastSpawnX + balance.spawnHalfWidth + offset;
            if (x >= width)
                x -= width;
            lastSpawnX = x - balance.spawnHalfWidth;
            return lastSpawnX;
        }

        private void TickWeapon(float dt, PlayerInput input)
        {
            bool wasReloading = Weapon.IsReloading;
            int ammoBefore = Weapon.Ammo;
            int fired = Weapon.Tick(dt, IsPeeking);
            if (Weapon.IsReloading && !wasReloading)
                Emit(GameEventType.ReloadStarted);
            if (Weapon.Ammo > ammoBefore)
                Emit(GameEventType.ReloadFinished);

            for (int i = 0; i < fired; i++)
                Fire(input.AimX, input.AimY);
            enemies.RemoveAll(enemy => enemy.IsDead);
        }

        private void Fire(float aimX, float aimY)
        {
            Emit(GameEventType.ShotFired, 0, aimX, aimY);
            foreach (Enemy enemy in HitScan.Resolve(enemies, aimX, aimY, Weapon.Pierce))
            {
                bool blocked = enemy.State == EnemyState.Guarding;
                bool charging = enemy.State == EnemyState.Charging;
                float dealt = enemy.TakeDamage(Weapon.Damage, aimX, aimY);
                Emit(blocked ? GameEventType.EnemyBlocked : GameEventType.EnemyHit, enemy.Id, aimX, aimY, dealt);

                if (enemy.IsDead)
                {
                    ScreenPoint p = Projection.ToScreen(enemy.X, enemy.Depth);
                    Emit(GameEventType.EnemyDied, enemy.Id, p.X, p.Y);
                }
                else if (charging && enemy is Boss boss && boss.WasInterrupted)
                {
                    Emit(GameEventType.BossInterrupted, enemy.Id, boss.WeakPoint.X, boss.WeakPoint.Y);
                }
            }
        }

        private void TickIncoming(float dt)
        {
            for (int i = incoming.Count - 1; i >= 0; i--)
            {
                Shot shot = incoming[i];
                shot.TimeToImpact -= dt;
                if (shot.TimeToImpact > Epsilon)
                    continue;
                incoming.RemoveAt(i);
                HitPlayer(shot);
            }
        }

        private void HitPlayer(Shot shot)
        {
            float health = Defender.Health;
            float cover = Defender.Cover;
            Defender.TakeHit(shot.Damage, IsPeeking);

            if (Defender.Cover < cover)
                Emit(GameEventType.CoverHit, shot.EnemyId, amount: cover - Defender.Cover);
            if (Defender.Cover <= 0f && cover > 0f)
                Emit(GameEventType.CoverBroken, shot.EnemyId);
            if (Defender.Health < health)
                Emit(GameEventType.PlayerHit, shot.EnemyId, amount: health - Defender.Health);
        }

        private void TickEnemies(float dt)
        {
            foreach (Enemy enemy in enemies)
            {
                EnemyState before = enemy.State;
                enemy.Tick(dt, incoming);
                if (enemy.State == EnemyState.Charging && before != EnemyState.Charging)
                    Emit(GameEventType.BossCharging, enemy.Id);
            }
        }

        /// <summary>一般波：全部出場且全滅。Boss 波：Boss 倒下就獲勝，不管剩下的小兵。</summary>
        private bool CheckWaveCleared()
        {
            if (Wave.boss)
            {
                if (enemies.Exists(enemy => enemy.Kind == EnemyKind.Boss))
                    return false;
            }
            else if (spawnedCount < spawnOrder.Count || enemies.Count > 0)
            {
                return false;
            }

            Emit(GameEventType.WaveCleared, amount: WaveNumber);
            if (WaveNumber >= WaveCount)
            {
                Finish(SessionPhase.Won, GameEventType.Won);
            }
            else
            {
                Finish(SessionPhase.ChoosingUpgrade, null);
                offers.AddRange(Upgrades.CreateOffers(balance.upgrades, Weapon, Defender, random));
            }
            return true;
        }

        private void Finish(SessionPhase phase, GameEventType? type)
        {
            Phase = phase;
            IsPeeking = false;
            incoming.Clear();
            if (type.HasValue)
                Emit(type.Value);
        }

        private void Emit(GameEventType type, int enemyId = 0, float x = 0f, float y = 0f, float amount = 0f)
        {
            events.Add(new GameEvent { Type = type, EnemyId = enemyId, X = x, Y = y, Amount = amount });
        }
    }
}
