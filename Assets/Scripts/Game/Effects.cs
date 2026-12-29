using System.Collections.Generic;
using CoverShooter.Art;
using CoverShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CoverShooter.Game
{
    /// <summary>所有手感特效，全部由 GameEvent 觸發，不影響規則。</summary>
    public sealed class Effects
    {
        private const int PoolSize = 64;
        private static readonly Color SparkColor = new Color(1f, 0.82f, 0.4f);
        private static readonly Color BlockColor = new Color(0.95f, 0.9f, 0.78f);
        private static readonly Color DustColor = new Color(0.72f, 0.75f, 0.8f);
        private static readonly Color HurtColor = new Color(1f, 0.2f, 0.25f);
        private static readonly Color BreakColor = new Color(1f, 0.75f, 0.35f);

        private readonly EffectsBalance balance;
        private readonly Transform world;
        private readonly WorldView view;
        private readonly Hud hud;
        private readonly Pool chunks, rings, tracers, flashes, shells, coins;
        private readonly TextPool numbers;
        private readonly SpriteRenderer vignette;
        private float shakeTime;
        private float shakeAmount;
        private float hurt;

        public Effects(EffectsBalance balance, Transform world, Transform overlay, WorldView view, Hud hud)
        {
            this.balance = balance;
            this.world = world;
            this.view = view;
            this.hud = hud;
            TimeWarp = new TimeWarp(balance);

            const int order = WorldView.EffectOrder;
            tracers = new Pool("Tracers", world, ShapeFactory.Square, order);
            flashes = new Pool("Flashes", world, ShapeFactory.Circle, order + 1);
            rings = new Pool("Rings", world, ShapeFactory.Ring, order + 2);
            chunks = new Pool("Chunks", world, ShapeFactory.Square, order + 3);
            shells = new Pool("Shells", world, view.ShellSprite, order + 3);
            coins = new Pool("Coins", world, ThemeArt.Get(ThemeImages.Coin, () => ShapeFactory.Figure("coin", Figures.Coin, 200f)), order + 3);
            numbers = new TextPool(world, order + 4);

            vignette = ShapeFactory.NewRenderer("Vignette", overlay, ShapeFactory.Picture("vignette", () => Scenery.Vignette(16f)), order + 10);
            vignette.color = Color.clear;
        }

        public TimeWarp TimeWarp { get; }

        public void Handle(List<GameEvent> events)
        {
            foreach (GameEvent e in events)
                Handle(e);
        }

        public void Update(GameSession session, float dt)
        {
            chunks.Update(dt);
            rings.Update(dt);
            tracers.Update(dt);
            flashes.Update(dt);
            shells.Update(dt);
            coins.Update(dt);
            numbers.Update(dt);

            hurt = Mathf.Max(0f, hurt - dt * 2f);
            bool fighting = session.Phase == SessionPhase.Fighting;
            bool danger = fighting && session.Defender.Health < session.Defender.MaxHealth * 0.3f;
            float pulse = danger ? 0.22f + 0.08f * Mathf.Sin(Time.time * 5f) : 0f;
            Color color = HurtColor;
            color.a = Mathf.Max(hurt * 0.5f, pulse);
            vignette.color = color;
            // 邊框的圖是 16 × 9，直式時拉成 9 × 16
            vignette.transform.localScale = Projection.Portrait ? new Vector3(9f / 16f, 16f / 9f, 1f) : Vector3.one;

            shakeTime = Mathf.Max(0f, shakeTime - dt);
            float strength = balance.shakeSeconds > 0f ? shakeAmount * shakeTime / balance.shakeSeconds : 0f;
            world.localPosition = Random.insideUnitCircle * strength;
        }

        public void Clear()
        {
            chunks.Clear();
            rings.Clear();
            tracers.Clear();
            flashes.Clear();
            shells.Clear();
            coins.Clear();
            numbers.Clear();
            TimeWarp.Reset();
            hurt = 0f;
            shakeTime = 0f;
        }

        private void Handle(GameEvent e)
        {
            var position = new Vector2(e.X, e.Y);
            switch (e.Type)
            {
                case GameEventType.ShotFired:
                    Shoot(position);
                    break;
                case GameEventType.EnemyHit:
                    view.FlashEnemy(e.EnemyId, false);
                    numbers.Spawn(position, Mathf.RoundToInt(e.Amount).ToString(), SparkColor, 34);
                    Burst(position, 4, SparkColor, 3.5f, 0.09f);
                    break;
                case GameEventType.EnemyBlocked:
                    view.FlashEnemy(e.EnemyId, true);
                    numbers.Spawn(position, "擋下", BlockColor, 24);
                    Burst(position, 3, BlockColor, 5f, 0.06f);
                    break;
                case GameEventType.EnemyDied:
                    Burst(position, 14, SparkColor, 5f, 0.16f);
                    Burst(position, 8, DustColor, 3f, 0.2f);
                    rings.Spawn(position, Vector2.zero, 0.3f, 0.4f, 2.4f, 0f, SparkColor);
                    break;
                case GameEventType.PlayerHit:
                    hurt = 1f;
                    view.HurtPlayer();
                    view.LungeEnemy(e.EnemyId);
                    Shake(balance.playerHitShake);
                    break;
                case GameEventType.CoverHit:
                    view.LungeEnemy(e.EnemyId);
                    Burst(new Vector2(Random.Range(-1.6f, 1.6f), -2.5f + Projection.StageY), 6, DustColor, 3f, 0.13f);
                    break;
                case GameEventType.CoverBroken:
                    for (int i = -2; i <= 2; i++)
                        Burst(new Vector2(i * 1.1f, -2.8f + Projection.StageY), 7, DustColor, 6f, 0.28f);
                    Shake(balance.coverBreakShake);
                    hud.ShowBanner("賭桌被打爛了！", HurtColor);
                    break;
                case GameEventType.WaveStarted:
                    hud.ShowBanner($"第 {Mathf.RoundToInt(e.Amount)} 波", Color.white);
                    break;
                case GameEventType.BossInterrupted:
                    TimeWarp.Trigger();
                    Burst(position, 30, BreakColor, 9f, 0.24f);
                    rings.Spawn(position, Vector2.zero, 0.5f, 0.5f, 7f, 0f, Color.white);
                    rings.Spawn(position, Vector2.zero, 0.7f, 0.3f, 4.5f, 0f, BreakColor);
                    flashes.Spawn(position, Vector2.zero, 0.25f, 3f, 0.5f, 0f, Color.white);
                    Shake(balance.bossBreakShake);
                    // 轉輪被打停，金幣噴出來
                    for (int i = 0; i < 28; i++)
                    {
                        var velocity = new Vector2(Random.Range(-4.5f, 4.5f), Random.Range(2f, 9f));
                        coins.SpawnFlipping(position, velocity, Random.Range(0.9f, 1.5f), 13f, Random.Range(9f, 18f));
                    }
                    hud.ShowBanner("打斷成功！", BreakColor);
                    break;
                case GameEventType.WaveCleared:
                    // 每一波的最後一擊用慢動作播完，選強化的畫面等它播完才出來
                    TimeWarp.TriggerFinisher();
                    break;
                case GameEventType.Won:
                    for (int i = 0; i < 4; i++)
                        Burst(new Vector2(Random.Range(-2f, 2f), Random.Range(-0.5f, 1.5f)), 14, SparkColor, 8f, 0.3f);
                    Shake(balance.bossBreakShake);
                    break;
            }
        }

        private void Shoot(Vector2 aim)
        {
            view.Kick();
            hud.Kick();
            Vector2 muzzle = view.Muzzle;
            Vector2 delta = aim - muzzle;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            tracers.SpawnLine((muzzle + aim) / 2f, angle, delta.magnitude, 0.05f, 0.06f, new Color(1f, 0.93f, 0.65f, 0.8f));

            // 彈殼從槍的右側彈出去，邊飛邊轉
            Vector2 right = Quaternion.Euler(0f, 0f, view.GunAngle) * Vector2.right;
            Vector2 velocity = right * Random.Range(2.2f, 3.4f) + Vector2.up * Random.Range(1.6f, 2.8f);
            shells.SpawnSpinning(view.EjectPort, velocity, 0.6f, 14f, -Random.Range(500f, 1000f));
        }

        private void Burst(Vector2 position, int count, Color color, float speed, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 velocity = Random.insideUnitCircle.normalized * (speed * Random.Range(0.35f, 1f));
                velocity.y += speed * 0.25f;
                chunks.Spawn(position, velocity, Random.Range(0.25f, 0.55f), size * Random.Range(0.6f, 1.2f), 0f, 9f, color);
            }
        }

        private void Shake(float amount)
        {
            // 小震動不能蓋掉還沒結束的大震動
            if (shakeTime > 0f && amount < shakeAmount * shakeTime / balance.shakeSeconds)
                return;
            shakeAmount = amount;
            shakeTime = balance.shakeSeconds;
        }

        /// <summary>固定數量的圖形特效，用完就從最舊的開始重複使用。</summary>
        private sealed class Pool
        {
            private readonly Item[] items = new Item[PoolSize];
            private int next;

            public Pool(string name, Transform parent, Sprite sprite, int order)
            {
                var root = new GameObject(name).transform;
                root.SetParent(parent, false);
                for (int i = 0; i < items.Length; i++)
                {
                    items[i] = new Item { Renderer = ShapeFactory.NewRenderer(name, root, sprite, order) };
                    items[i].Renderer.enabled = false;
                }
            }

            public void Spawn(Vector2 position, Vector2 velocity, float life, float fromSize, float toSize, float gravity, Color color)
            {
                Item item = Take(position, life, color);
                item.Velocity = velocity;
                item.Gravity = gravity;
                item.From = Vector2.one * fromSize;
                item.To = Vector2.one * toSize;
                item.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, velocity == Vector2.zero ? 0f : Random.Range(0f, 360f));
                item.Apply();
            }

            /// <summary>照圖原本的大小丟出去，邊飛邊轉。</summary>
            public void SpawnSpinning(Vector2 position, Vector2 velocity, float life, float gravity, float spin)
            {
                Item item = Take(position, life, Color.white);
                item.Velocity = velocity;
                item.Gravity = gravity;
                item.Spin = spin;
                item.From = item.To = Vector2.one;
                item.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                item.Apply();
            }

            /// <summary>像金幣一樣丟出去，邊飛邊翻面。</summary>
            public void SpawnFlipping(Vector2 position, Vector2 velocity, float life, float gravity, float flip)
            {
                Item item = Take(position, life, Color.white);
                item.Velocity = velocity;
                item.Gravity = gravity;
                item.Flip = flip;
                item.From = item.To = Vector2.one;
                item.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
                item.Apply();
            }

            public void SpawnLine(Vector2 position, float angle, float length, float width, float life, Color color)
            {
                Item item = Take(position, life, color);
                item.Velocity = Vector2.zero;
                item.Gravity = 0f;
                item.From = new Vector2(length, width);
                item.To = new Vector2(length, 0f);
                item.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                item.Apply();
            }

            public void Update(float dt)
            {
                foreach (Item item in items)
                {
                    if (!item.Renderer.enabled)
                        continue;
                    item.Age += dt;
                    if (item.Age >= item.Life)
                    {
                        item.Renderer.enabled = false;
                        continue;
                    }
                    item.Velocity.y -= item.Gravity * dt;
                    item.Renderer.transform.localPosition += (Vector3)(item.Velocity * dt);
                    if (item.Spin != 0f)
                        item.Renderer.transform.Rotate(0f, 0f, item.Spin * dt);
                    item.Apply();
                }
            }

            public void Clear()
            {
                foreach (Item item in items)
                    item.Renderer.enabled = false;
            }

            private Item Take(Vector2 position, float life, Color color)
            {
                Item item = items[next];
                next = (next + 1) % items.Length;
                item.Age = 0f;
                item.Spin = 0f;
                item.Flip = 0f;
                item.Life = life;
                item.Color = color;
                item.Renderer.enabled = true;
                item.Renderer.transform.localPosition = position;
                return item;
            }

            private sealed class Item
            {
                public SpriteRenderer Renderer;
                public Vector2 Velocity, From, To;
                public float Gravity, Age, Life, Spin, Flip;
                public Color Color;

                public void Apply()
                {
                    float t = Age / Life;
                    Vector2 size = Vector2.Lerp(From, To, t);
                    // 金幣在空中翻面：把寬度壓扁再放開
                    float width = Flip == 0f ? 1f : Mathf.Max(0.12f, Mathf.Abs(Mathf.Cos(Age * Flip)));
                    Renderer.transform.localScale = new Vector3(size.x * width, size.y, 1f);
                    Color color = Color;
                    color.a *= 1f - t * t;
                    Renderer.color = color;
                }
            }
        }

        /// <summary>往上飄的傷害數字。</summary>
        private sealed class TextPool
        {
            private const float Life = 0.6f;
            private const float UnitsPerGameUnit = 100f;

            private readonly Text[] texts = new Text[PoolSize];
            private readonly float[] ages = new float[PoolSize];
            private int next;

            public TextPool(Transform parent, int order)
            {
                var root = new GameObject("Numbers", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                root.transform.SetParent(parent, false);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                // 要在切換成 World Space 之後設定，理由同 Hud
                root.transform.localPosition = Vector3.zero;
                root.transform.localScale = Vector3.one / UnitsPerGameUnit;
                canvas.sortingOrder = order;
                root.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;

                Font font = Resources.Load<Font>("Fonts/NotoSansTC-Game");
                for (int i = 0; i < texts.Length; i++)
                {
                    Text text = new GameObject("Number", typeof(RectTransform)).AddComponent<Text>();
                    text.transform.SetParent(root.transform, false);
                    text.font = font;
                    text.alignment = TextAnchor.MiddleCenter;
                    text.horizontalOverflow = HorizontalWrapMode.Overflow;
                    text.verticalOverflow = VerticalWrapMode.Overflow;
                    text.raycastTarget = false;
                    text.enabled = false;
                    texts[i] = text;
                }
            }

            public void Spawn(Vector2 position, string content, Color color, int size)
            {
                Text text = texts[next];
                ages[next] = 0f;
                next = (next + 1) % texts.Length;
                text.text = content;
                text.color = color;
                text.fontSize = size;
                text.enabled = true;
                text.rectTransform.anchoredPosition = (position + new Vector2(Random.Range(-0.25f, 0.25f), 0.3f)) * UnitsPerGameUnit;
            }

            public void Update(float dt)
            {
                for (int i = 0; i < texts.Length; i++)
                {
                    Text text = texts[i];
                    if (!text.enabled)
                        continue;
                    ages[i] += dt;
                    if (ages[i] >= Life)
                    {
                        text.enabled = false;
                        continue;
                    }
                    text.rectTransform.anchoredPosition += new Vector2(0f, 110f * dt);
                    Color color = text.color;
                    color.a = Mathf.Clamp01((Life - ages[i]) / Life * 2f);
                    text.color = color;
                }
            }

            public void Clear()
            {
                foreach (Text text in texts)
                    text.enabled = false;
            }
        }
    }
}
