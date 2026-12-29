using System.Collections.Generic;
using CoverShooter.Art;
using CoverShooter.Core;
using UnityEngine;

namespace CoverShooter.Game
{
    /// <summary>把 GameSession 的狀態畫出來：背景、敵人、飛行中的子彈、掩體和角色。</summary>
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

        private const float PlayerScale = 0.95f;
        private static readonly Vector2 PeekPosition = new Vector2(0f, -3.02f);
        private static readonly Vector2 DuckPosition = new Vector2(0f, -3.3f);
        private static readonly Vector2 CoverPosition = new Vector2(0f, -3.05f);
        /// <summary>敵人瞄準與子彈飛向的位置。</summary>
        private static readonly Vector2 TargetPosition = new Vector2(0f, -2.75f);

        private readonly Transform root;
        private readonly Balance balance;
        private readonly Dictionary<int, EnemyView> enemies = new Dictionary<int, EnemyView>();
        private readonly Dictionary<Shot, ShotView> shots = new Dictionary<Shot, ShotView>();
        private readonly List<int> goneEnemies = new List<int>();
        private readonly List<Shot> goneShots = new List<Shot>();
        private readonly HashSet<int> aliveIds = new HashSet<int>();
        private readonly HashSet<Shot> flying = new HashSet<Shot>();

        private readonly Sprite[] coverSprites = new Sprite[4];
        private readonly Sprite peekSprite, duckSprite, peekWhite, duckWhite;
        private readonly SpriteRenderer cover;
        private readonly Transform player;
        private readonly SpriteRenderer playerBody, playerFlash, gun;
        private float recoil;
        private float hurt;

        public WorldView(Transform root, Balance balance)
        {
            this.root = root;
            this.balance = balance;

            SpriteRenderer background = ShapeFactory.NewRenderer("Background", root,
                ShapeFactory.Picture("background", () => Scenery.Background(90f)), BackgroundOrder);
            // 比畫面大一點，震動時才不會露出邊緣
            background.transform.localScale = Vector3.one * 1.08f;

            for (int i = 0; i < coverSprites.Length; i++)
            {
                int stage = i;
                coverSprites[i] = ShapeFactory.Figure("cover" + i, () => Figures.Cover(stage), 128f);
            }
            cover = ShapeFactory.NewRenderer("Cover", root, coverSprites[0], CoverOrder);
            cover.transform.localPosition = CoverPosition;
            cover.transform.localScale = Vector3.one * 1.15f;

            peekSprite = ShapeFactory.Figure("peek", Figures.PlayerPeeking, 128f);
            peekWhite = ShapeFactory.FigureWhite("peek", Figures.PlayerPeeking, 128f);
            duckSprite = ShapeFactory.Figure("duck", Figures.PlayerDucking, 128f);
            duckWhite = ShapeFactory.FigureWhite("duck", Figures.PlayerDucking, 128f);
            player = new GameObject("Player").transform;
            player.SetParent(root, false);
            player.localPosition = DuckPosition;
            player.localScale = Vector3.one * PlayerScale;
            playerBody = ShapeFactory.NewRenderer("Body", player, duckSprite, PlayerOrder);
            playerFlash = ShapeFactory.NewRenderer("Flash", player, duckWhite, PlayerOrder + 1);
            gun = ShapeFactory.NewRenderer("Gun", player, ShapeFactory.Figure("gun", Figures.PlayerGun, 128f), PlayerOrder + 2);

            // 先把敵人的圖畫好，第一次出場才不會卡頓
            EnemyView.Preload();
        }

        /// <summary>槍口位置（遊戲座標）。</summary>
        public Vector2 Muzzle => root.InverseTransformPoint(gun.transform.TransformPoint(new Vector3(0f, 1.1f, 0f)));

        public void Kick() => recoil = 1f;

        public void HurtPlayer() => hurt = 1f;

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

        public void Sync(GameSession session, Vector2 aim, float dt)
        {
            SyncEnemies(session, dt);
            SyncShots(session);
            SyncPlayer(session, aim, dt);
        }

        private void SyncEnemies(GameSession session, float dt)
        {
            aliveIds.Clear();
            foreach (Enemy enemy in session.Enemies)
            {
                aliveIds.Add(enemy.Id);
                if (!enemies.TryGetValue(enemy.Id, out EnemyView view))
                    enemies[enemy.Id] = view = new EnemyView(enemy, root, AimSeconds(enemy.Kind), EnemyOrder, AimLineOrder);
                view.Sync(TargetPosition, dt);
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

        private float AimSeconds(EnemyKind kind)
        {
            string name = kind.ToString();
            foreach (EnemyBalance enemy in balance.enemies)
            {
                if (enemy.kind == name)
                    return Mathf.Max(0.01f, enemy.aimSeconds);
            }
            return 1f;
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
                    Vector2 origin = enemies.TryGetValue(shot.EnemyId, out EnemyView shooter)
                        ? shooter.MuzzlePosition(shot.Damage >= balance.boss.ultimateDamage)
                        : new Vector2(0f, 1f);
                    shots[shot] = view = new ShotView(shot, origin, root, ShotOrder);
                }
                view.Sync(TargetPosition);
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

            bool peeking = session.IsPeeking;
            playerBody.sprite = peeking ? peekSprite : duckSprite;
            playerFlash.sprite = peeking ? peekWhite : duckWhite;
            Vector2 target = peeking ? PeekPosition : DuckPosition;
            player.localPosition = Vector2.Lerp(player.localPosition, target, 1f - Mathf.Exp(-25f * dt));

            hurt = Mathf.Max(0f, hurt - dt * 6f);
            playerFlash.color = new Color(1f, 0.35f, 0.35f, hurt * 0.75f);

            recoil = Mathf.Max(0f, recoil - dt * 12f);
            if (peeking)
            {
                Vector2 shoulder = new Vector2(0.5f, 0.5f);
                Vector2 direction = aim - ((Vector2)player.localPosition + shoulder * PlayerScale);
                float angle = Mathf.Clamp(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f, -75f, 75f);
                // 指標在角色下方時 Atan2 會跳到另一側
                if (direction.y < 0f)
                    angle = direction.x < 0f ? 75f : -75f;
                Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
                gun.transform.localRotation = rotation;
                gun.transform.localPosition = (Vector3)shoulder + rotation * new Vector3(0f, -0.12f * recoil, 0f);
            }
            else
            {
                gun.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
                gun.transform.localPosition = new Vector3(0.6f, -0.62f, 0f);
            }
        }
    }
}
