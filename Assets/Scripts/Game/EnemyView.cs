using CoverShooter.Art;
using CoverShooter.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CoverShooter.Game
{
    /// <summary>一個敵人的畫面。狀態要一眼看得出來：槍兵瞄準線、盾牌舉放、Boss 核心開合與蓄力圈。</summary>
    public sealed class EnemyView
    {
        private static readonly Color FarTint = new Color(0.5f, 0.45f, 0.65f);

        private const float PixelsPerUnit = 128f;
        private const float BossPixelsPerUnit = 110f;
        // 冷青色只留給敵人的攻擊：瞄準線、蓄力圈、子彈
        private static readonly Color AimColor = new Color(0.2f, 0.92f, 0.98f);
        private static readonly Color ChargeColor = new Color(0.75f, 1f, 1f);
        private const float JackpotSeconds = 0.9f;

        private readonly Enemy enemy;
        private readonly GameObject root;
        private readonly SortingGroup group;
        private readonly SpriteRenderer body, bodyFlash;
        private readonly SpriteRenderer plate, plateFlash;
        private readonly SpriteRenderer armor, core, chargeRing, jackpot;
        private Vector3 weakPoint;
        private bool wasCharging;
        private float jackpotTime;
        private readonly SpriteRenderer aimLine;
        private readonly SpriteRenderer healthBack, healthFill;
        private readonly int baseOrder;
        private readonly float phase;

        private float time;
        private float flash, blockFlash, lunge;
        private float shieldDown;

        public EnemyView(Enemy enemy, Transform parent, int baseOrder, int aimLineOrder)
        {
            this.enemy = enemy;
            this.baseOrder = baseOrder;
            phase = enemy.Id * 1.7f;

            root = new GameObject(enemy.Kind + " " + enemy.Id);
            root.transform.SetParent(parent, false);
            group = root.AddComponent<SortingGroup>();

            body = ShapeFactory.NewRenderer("Body", root.transform, BodySprite(enemy.Kind, false), 0);
            // 腳下的影子，讓敵人站在地板上而不是浮著
            float width = body.sprite.rect.width / body.sprite.pixelsPerUnit, height = body.sprite.rect.height / body.sprite.pixelsPerUnit;
            SpriteRenderer shadow = ShapeFactory.NewRenderer("Shadow", root.transform, ShapeFactory.Circle, -1);
            shadow.color = new Color(0f, 0f, 0f, 0.45f);
            shadow.transform.localPosition = new Vector3(0f, -height * 0.47f, 0f);
            shadow.transform.localScale = new Vector3(width * 0.85f, width * 0.16f, 1f);
            if (enemy.Kind == EnemyKind.Boss)
            {
                core = ShapeFactory.NewRenderer("Core", root.transform, CoreSprite, 1);
                armor = ShapeFactory.NewRenderer("Armor", root.transform, ArmorSprite, 2);
                chargeRing = ShapeFactory.NewRenderer("Charge", root.transform, ShapeFactory.Ring, 5);
                jackpot = ShapeFactory.NewRenderer("Jackpot", root.transform,
                    ThemeArt.Get(ThemeImages.BossJackpot, () => ShapeFactory.Figure("bossJackpot", Figures.Jackpot, BossPixelsPerUnit)), 3);
                jackpot.enabled = false;
                weakPoint = WeakPointOffset();
                core.transform.localPosition = armor.transform.localPosition = chargeRing.transform.localPosition = jackpot.transform.localPosition = weakPoint;
            }
            bodyFlash = ShapeFactory.NewRenderer("Flash", root.transform, BodySprite(enemy.Kind, true), 3);
            bodyFlash.color = Color.clear;

            if (enemy.Kind == EnemyKind.Shield)
            {
                plate = ShapeFactory.NewRenderer("Plate", root.transform, PlateSprite(false), 4);
                plateFlash = ShapeFactory.NewRenderer("PlateFlash", plate.transform, PlateSprite(true), 5);
                plateFlash.color = Color.clear;
            }

            if (enemy.Kind == EnemyKind.Rifleman)
            {
                aimLine = ShapeFactory.NewRenderer("AimLine", parent, ShapeFactory.Square, aimLineOrder);
                aimLine.enabled = false;
            }

            if (enemy.Kind != EnemyKind.Boss)
            {
                float top = enemy.Kind == EnemyKind.Rifleman ? 1.35f : 1.05f;
                healthBack = ShapeFactory.NewRenderer("HealthBack", root.transform, ShapeFactory.Square, 6);
                healthBack.color = new Color(0.06f, 0.08f, 0.13f, 0.85f);
                healthBack.transform.localPosition = new Vector3(0f, top, 0f);
                healthBack.transform.localScale = new Vector3(1.08f, 0.16f, 1f);
                healthFill = ShapeFactory.NewRenderer("HealthFill", root.transform, ShapeFactory.Square, 7);
                healthFill.color = new Color(1f, 0.42f, 0.4f);
                healthFill.transform.localPosition = new Vector3(0f, top, 0f);
            }
        }

        private static Sprite CoreSprite => ThemeArt.Get(ThemeImages.BossReels, () => ShapeFactory.Figure("bossCore", Figures.BossCore, BossPixelsPerUnit));

        private static Sprite ArmorSprite => ThemeArt.Get(ThemeImages.BossShutter, () => ShapeFactory.Figure("bossArmor", Figures.BossArmor, BossPixelsPerUnit));

        public static void Preload()
        {
            foreach (EnemyKind kind in new[] { EnemyKind.Rusher, EnemyKind.Rifleman, EnemyKind.Shield, EnemyKind.Boss })
            {
                BodySprite(kind, false);
                BodySprite(kind, true);
            }
            PlateSprite(false);
            PlateSprite(true);
            _ = CoreSprite;
            _ = ArmorSprite;
        }

        public void Flash(bool blocked)
        {
            if (blocked)
                blockFlash = 1f;
            else
                flash = 1f;
        }

        public void Lunge() => lunge = 1f;

        /// <summary>子彈射出的位置（遊戲座標）。</summary>
        public Vector2 MuzzlePosition(bool ultimate)
        {
            Vector3 local;
            switch (enemy.Kind)
            {
                case EnemyKind.Rifleman:
                    local = new Vector3(0.52f, -0.6f, 0f);
                    break;
                case EnemyKind.Boss:
                    local = ultimate ? WeakPointOffset() : new Vector3(-2.25f, -1.6f, 0f);
                    break;
                default:
                    local = Vector3.zero;
                    break;
            }
            return root.transform.localPosition + local * root.transform.localScale.x;
        }

        public void Sync(Vector2 target, float dt)
        {
            time += dt;
            flash = Mathf.Max(0f, flash - dt * 12f);
            blockFlash = Mathf.Max(0f, blockFlash - dt * 12f);
            lunge = Mathf.Max(0f, lunge - dt * 5f);

            ScreenPoint p = Projection.ToScreen(enemy.X, enemy.Depth);
            float bob = Mathf.Abs(Mathf.Sin(time * 7f + phase)) * 0.07f * (IsWalking ? 1f : 0.25f);
            float shiver = enemy.Kind == EnemyKind.Boss && enemy.State == EnemyState.Exposed ? Mathf.Sin(time * 45f) * 0.06f : 0f;
            float strike = Mathf.Sin(lunge * Mathf.PI) * 0.3f;
            root.transform.localPosition = new Vector3(p.X + shiver * p.Scale, p.Y + (bob - strike) * p.Scale, 0f);
            root.transform.localScale = Vector3.one * p.Scale;
            group.sortingOrder = baseOrder + Mathf.RoundToInt((1f - enemy.Depth) * 1000f);

            // 越遠越暗、偏冷色，做出景深；Boss 的顏色另外管
            if (enemy.Kind != EnemyKind.Boss)
                body.color = Color.Lerp(Color.white, FarTint, Mathf.Clamp01((1f - p.Scale) / 0.6f) * 0.5f);

            // Boss 很大又一直被打，閃太亮會刺眼
            bodyFlash.color = new Color(1f, 1f, 1f, flash * (enemy.Kind == EnemyKind.Boss ? 0.25f : 0.85f));
            SyncHealthBar();
            if (plate != null)
                SyncShield(dt);
            if (aimLine != null)
                SyncAimLine(target);
            if (enemy is Boss boss)
                SyncBoss(boss, dt);
        }

        public void Destroy()
        {
            Object.Destroy(root);
            if (aimLine != null)
                Object.Destroy(aimLine.gameObject);
        }

        private bool IsWalking => enemy.State == EnemyState.Advancing || (enemy.Kind == EnemyKind.Shield && enemy.State == EnemyState.Guarding);

        private void SyncHealthBar()
        {
            if (healthFill == null)
                return;
            float ratio = enemy.Health / enemy.MaxHealth;
            bool visible = ratio < 1f;
            healthBack.enabled = healthFill.enabled = visible;
            Vector3 position = healthFill.transform.localPosition;
            position.x = (ratio - 1f) * 0.5f;
            healthFill.transform.localPosition = position;
            healthFill.transform.localScale = new Vector3(ratio, 0.09f, 1f);
        }

        private void SyncShield(float dt)
        {
            shieldDown = Mathf.MoveTowards(shieldDown, enemy.State == EnemyState.Exposed ? 1f : 0f, dt * 6f);
            float t = Mathf.SmoothStep(0f, 1f, shieldDown);
            plate.transform.localPosition = Vector3.Lerp(new Vector3(0f, -0.1f, 0f), new Vector3(-0.78f, -0.45f, 0f), t);
            plate.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.72f, t);
            plate.transform.localRotation = Quaternion.Euler(0f, 0f, 22f * t);
            plateFlash.color = new Color(1f, 0.95f, 0.6f, blockFlash * 0.8f);
        }

        private void SyncAimLine(Vector2 target)
        {
            bool aiming = enemy.State == EnemyState.Aiming;
            aimLine.enabled = aiming;
            if (!aiming)
                return;

            float progress = enemy.AimProgress;
            // 快開火時變粗並快速閃爍
            bool urgent = progress > 0.75f;
            float blink = urgent && Mathf.Repeat(time, 0.1f) < 0.05f ? 0.35f : 1f;
            Color color = AimColor;
            color.a = Mathf.Lerp(0.25f, 0.95f, progress) * blink;
            aimLine.color = color;

            Vector2 from = MuzzlePosition(false);
            Vector2 delta = target - from;
            aimLine.transform.localPosition = (from + target) / 2f;
            aimLine.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            aimLine.transform.localScale = new Vector3(delta.magnitude, urgent ? 0.06f : 0.03f, 1f);
        }

        private void SyncBoss(Boss boss, float dt)
        {
            bool charging = boss.State == EnemyState.Charging;
            bool stunned = boss.State == EnemyState.Exposed;
            // 蓄力沒被打斷：轉輪停在 777，大招飛出去
            if (wasCharging && !charging && !stunned)
                jackpotTime = JackpotSeconds;
            wasCharging = charging;
            jackpotTime = stunned ? 0f : Mathf.Max(0f, jackpotTime - dt);
            jackpot.enabled = jackpotTime > 0f;
            jackpot.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Clamp01(jackpotTime / JackpotSeconds - 0.7f) / 0.3f);
            // 蓄力時轉輪上下抖，看起來在轉
            core.transform.localPosition = weakPoint + new Vector3(0f, charging ? Mathf.Sin(time * 70f) * 0.05f : 0f, 0f);
            armor.enabled = !charging && !stunned && jackpotTime <= 0f;
            body.color = stunned ? new Color(0.6f, 0.6f, 0.7f) : Color.white;
            core.color = stunned ? new Color(0.45f, 0.4f, 0.5f) : Color.white;
            core.transform.localScale = Vector3.one * (charging ? 1f + 0.08f * Mathf.Sin(time * 14f) : 0.9f);

            // 圈圈縮到核心大小時就會放出大招
            chargeRing.enabled = charging;
            float size = Mathf.Lerp(4.2f, 1.3f, boss.ChargeProgress);
            chargeRing.transform.localScale = new Vector3(size, size, 1f);
            chargeRing.color = Color.Lerp(ChargeColor, AimColor, boss.ChargeProgress);
        }

        private Vector3 WeakPointOffset()
        {
            var boss = (Boss)enemy;
            ScreenPoint center = Projection.ToScreen(boss.X, boss.Depth);
            ScreenPoint weak = boss.WeakPoint;
            return new Vector3((weak.X - center.X) / center.Scale, (weak.Y - center.Y) / center.Scale, 0f);
        }

        private static Sprite BodySprite(EnemyKind kind, bool white)
        {
            float ppu = kind == EnemyKind.Boss ? BossPixelsPerUnit : PixelsPerUnit;
            System.Func<Drawing> draw;
            ThemeImage image;
            switch (kind)
            {
                case EnemyKind.Rusher:
                    draw = Figures.Rusher;
                    image = ThemeImages.Rusher;
                    break;
                case EnemyKind.Rifleman:
                    draw = Figures.Rifleman;
                    image = ThemeImages.Rifleman;
                    break;
                case EnemyKind.Shield:
                    draw = Figures.ShieldBody;
                    image = ThemeImages.Shield;
                    break;
                default:
                    draw = Figures.BossBody;
                    image = ThemeImages.Boss;
                    break;
            }
            string key = "enemy" + kind;
            return white
                ? ThemeArt.GetWhite(image, () => ShapeFactory.FigureWhite(key, draw, ppu))
                : ThemeArt.Get(image, () => ShapeFactory.Figure(key, draw, ppu));
        }

        private static Sprite PlateSprite(bool white) => white
            ? ThemeArt.GetWhite(ThemeImages.ShieldPlate, () => ShapeFactory.FigureWhite("plate", Figures.ShieldPlate, PixelsPerUnit))
            : ThemeArt.Get(ThemeImages.ShieldPlate, () => ShapeFactory.Figure("plate", Figures.ShieldPlate, PixelsPerUnit));
    }

    /// <summary>飛向玩家的子彈，越靠近越大；傷害越高也越大。</summary>
    public sealed class ShotView
    {
        private readonly Shot shot;
        private readonly Vector2 origin;
        private readonly SpriteRenderer glow;
        private readonly float size;
        private readonly bool picture;

        public ShotView(Shot shot, Vector2 origin, Transform parent, int order, bool ultimate)
        {
            this.shot = shot;
            this.origin = origin;
            size = Mathf.Clamp(0.25f + shot.Damage / 120f, 0.3f, 1.6f);
            Sprite card = ThemeArt.Get(ThemeImages.Shot);
            Sprite image = ultimate ? ThemeArt.Get(ThemeImages.ShotUltimate) ?? card : card;
            picture = image != null;
            glow = ShapeFactory.NewRenderer("Shot", parent, image ?? ShapeFactory.Circle, order);
            if (picture)
                return;
            glow.color = new Color(0.2f, 0.92f, 0.98f, 0.9f);
            SpriteRenderer center = ShapeFactory.NewRenderer("Center", glow.transform, ShapeFactory.Circle, order + 1);
            center.color = new Color(0.9f, 1f, 1f);
            center.transform.localScale = Vector3.one * 0.55f;
        }

        public void Sync(Vector2 target)
        {
            float t = 1f - Mathf.Clamp01(shot.TimeToImpact / shot.TravelSeconds);
            glow.transform.localPosition = Vector2.Lerp(origin, target, t);
            glow.transform.localScale = Vector3.one * (size * Mathf.Lerp(0.5f, 1.15f, t));
            // 自己放的圖是一張牌，邊飛邊轉
            if (picture)
                glow.transform.localRotation = Quaternion.Euler(0f, 0f, t * 540f);
        }

        public void Destroy() => Object.Destroy(glow.gameObject);
    }
}
