using System.Collections.Generic;
using CoverShooter.Art;
using CoverShooter.Core;
using UnityEngine;

namespace CoverShooter.Game
{
    /// <summary>把 GameSession 的狀態畫出來：背景、敵人、飛行中的子彈、掩體；主角交給 PlayerView。</summary>
    public sealed class WorldView
    {
        // 前後順序：背景 < 敵人（越近越前）< 掩體 < 角色 < 瞄準線與子彈 < 特效
        private const int BackgroundOrder = -100;
        private const int EnemyOrder = 0;
        private const int CoverOrder = 1100;
        private const int PlayerOrder = 1110;
        private const int AimLineOrder = 1120;
        private const int ShotOrder = 1130;
        public const int EffectOrder = 1200;

        private static readonly Vector2 CoverPosition = new Vector2(0f, -3.05f);
        /// <summary>自己放的掩體圖，底邊貼在這個高度。</summary>
        private const float CoverGroundY = -4f;
        /// <summary>敵人瞄準與子彈飛向的位置。</summary>
        private static readonly Vector2 TargetPosition = new Vector2(0f, -2.75f);

        private readonly Transform root;
        /// <summary>主角和掩體站的地方；手機直立時整個往下移到畫面底部。</summary>
        private readonly Transform stage;
        private readonly GameObject background;
        private GameObject backgroundTall;
        private readonly Balance balance;
        private readonly Dictionary<int, EnemyView> enemies = new Dictionary<int, EnemyView>();
        private readonly Dictionary<Shot, ShotView> shots = new Dictionary<Shot, ShotView>();
        private readonly List<int> goneEnemies = new List<int>();
        private readonly List<Shot> goneShots = new List<Shot>();
        private readonly HashSet<int> aliveIds = new HashSet<int>();
        private readonly HashSet<Shot> flying = new HashSet<Shot>();

        private readonly Sprite[] coverSprites = new Sprite[4];
        private readonly SpriteRenderer cover;
        private readonly PlayerView player;

        public WorldView(Transform root, Balance balance, CharacterSkin character)
        {
            this.root = root;
            this.balance = balance;

            background = NewBackground("Background", ThemeImages.Background, false,
                () => ShapeFactory.Picture("background", () => Scenery.Background(90f)));

            stage = new GameObject("Stage").transform;
            stage.SetParent(root, false);

            // 四張掩體要一起換：自己放的圖對位點在底邊，和程式畫的不一樣，不能混用
            bool ownCover = true;
            for (int i = 0; i < coverSprites.Length; i++)
                ownCover &= ThemeArt.Has(ThemeImages.Cover(i));
            for (int i = 0; i < coverSprites.Length; i++)
            {
                int stage = i;
                coverSprites[i] = ownCover
                    ? ThemeArt.Get(ThemeImages.Cover(stage))
                    : ShapeFactory.Figure("cover" + i, () => Figures.Cover(stage), 128f);
            }
            cover = ShapeFactory.NewRenderer("Cover", stage, coverSprites[0], CoverOrder);
            cover.transform.localPosition = ownCover ? new Vector2(0f, CoverGroundY) : CoverPosition;
            cover.transform.localScale = Vector3.one * (ownCover ? 1f : 1.15f);

            player = new PlayerView(stage, character, PlayerOrder);
            ShellSprite = character.Shell;

            // 先把敵人的圖畫好，第一次出場才不會卡頓
            EnemyView.Preload();
        }

        /// <summary>槍口位置（遊戲座標）。</summary>
        public Vector2 Muzzle => player.Muzzle + StageOffset;

        /// <summary>彈殼彈出來的位置（遊戲座標）和槍的角度（0 是槍口朝上）。</summary>
        public Vector2 EjectPort => player.EjectPort + StageOffset;

        public Vector2 EjectDirection => player.EjectDirection;

        public Sprite ShellSprite { get; }

        public void Kick() => player.Kick();

        public void HurtPlayer() => player.Hurt();

        public void FlashEnemy(int id, bool blocked)
        {
            if (enemies.TryGetValue(id, out EnemyView view))
                view.Flash(blocked);
        }

        public void LungeEnemy(int id)
        {
            if (enemies.TryGetValue(id, out EnemyView view))
                view.Lunge();
        }

        private static Vector2 StageOffset => new Vector2(0f, Projection.StageY);

        public void Sync(GameSession session, Vector2 aim, float dt)
        {
            ApplyOrientation();
            SyncEnemies(session, dt);
            SyncShots(session);
            SyncPlayer(session, aim, dt);
        }

        private void ApplyOrientation()
        {
            bool portrait = Projection.Portrait;
            stage.localPosition = StageOffset;
            // 直式的背景第一次用到才準備，只在電腦上玩的人不用等
            if (portrait && backgroundTall == null)
            {
                backgroundTall = NewBackground("BackgroundTall", ThemeImages.BackgroundPortrait, true,
                    () => ShapeFactory.Picture("backgroundTall", () => Scenery.Background(90f, true)));
            }
            if (background.activeSelf == portrait)
                background.SetActive(!portrait);
            if (backgroundTall != null && backgroundTall.activeSelf != portrait)
                backgroundTall.SetActive(portrait);
        }

        /// <summary>
        /// 背景。自己放的圖如果牆和地板的交界不在敵人走出來的地方（theme.json 寫了交界在哪），
        /// 就從交界切成牆和地板兩塊各自擺，讓交界對上。
        /// </summary>
        private GameObject NewBackground(string name, ThemeImage image, bool portrait, System.Func<Sprite> fallback)
        {
            var group = new GameObject(name);
            group.transform.SetParent(root, false);
            // 比畫面大一點，震動時才不會露出邊緣
            group.transform.localScale = Vector3.one * 1.08f;

            float line = portrait ? ThemeArt.Settings.horizonPortrait : ThemeArt.Settings.horizon;
            BackgroundParts parts = BackgroundFit.Fit(line, portrait);
            if (!parts.Split || !ThemeArt.Has(image))
            {
                ShapeFactory.NewRenderer("Picture", group.transform, ThemeArt.Get(image, fallback), BackgroundOrder);
                return group;
            }

            SpriteRenderer wall = ShapeFactory.NewRenderer("Wall", group.transform, ThemeArt.Slice(image, 0f, line, 0f), BackgroundOrder);
            wall.transform.localPosition = new Vector3(0f, parts.LineY, 0f);
            wall.transform.localScale = new Vector3(1f, parts.WallScale, 1f);
            SpriteRenderer floor = ShapeFactory.NewRenderer("Floor", group.transform, ThemeArt.Slice(image, line, 1f, 1f), BackgroundOrder);
            floor.transform.localPosition = new Vector3(0f, parts.LineY, 0f);
            floor.transform.localScale = new Vector3(1f, parts.FloorScale, 1f);
            return group;
        }

        private void SyncEnemies(GameSession session, float dt)
        {
            aliveIds.Clear();
            foreach (Enemy enemy in session.Enemies)
            {
                aliveIds.Add(enemy.Id);
                if (!enemies.TryGetValue(enemy.Id, out EnemyView view))
                    enemies[enemy.Id] = view = new EnemyView(enemy, root, EnemyOrder, AimLineOrder);
                view.Sync(TargetPosition + StageOffset, dt);
            }

            goneEnemies.Clear();
            foreach (int id in enemies.Keys)
            {
                if (!aliveIds.Contains(id))
                    goneEnemies.Add(id);
            }
            foreach (int id in goneEnemies)
            {
                enemies[id].Destroy();
                enemies.Remove(id);
            }
        }

        private void SyncShots(GameSession session)
        {
            flying.Clear();
            foreach (Shot shot in session.IncomingShots)
            {
                // 貼身攻擊沒有飛行過程
                if (shot.TravelSeconds <= 0f)
                    continue;
                flying.Add(shot);
                if (!shots.TryGetValue(shot, out ShotView view))
                {
                    bool ultimate = shot.Damage >= balance.boss.ultimateDamage;
                    Vector2 origin = enemies.TryGetValue(shot.EnemyId, out EnemyView shooter)
                        ? shooter.MuzzlePosition(ultimate)
                        : new Vector2(0f, 1f);
                    shots[shot] = view = new ShotView(shot, origin, root, ShotOrder, ultimate);
                }
                view.Sync(TargetPosition + StageOffset);
            }

            goneShots.Clear();
            foreach (Shot shot in shots.Keys)
            {
                if (!flying.Contains(shot))
                    goneShots.Add(shot);
            }
            foreach (Shot shot in goneShots)
            {
                shots[shot].Destroy();
                shots.Remove(shot);
            }
        }

        private void SyncPlayer(GameSession session, Vector2 aim, float dt)
        {
            Defender defender = session.Defender;
            float ratio = defender.Cover / defender.MaxCover;
            cover.sprite = coverSprites[ratio > 0.66f ? 0 : ratio > 0.33f ? 1 : ratio > 0f ? 2 : 3];

            player.Sync(session.IsPeeking, session.Weapon, aim - StageOffset, dt);
        }
    }
}
