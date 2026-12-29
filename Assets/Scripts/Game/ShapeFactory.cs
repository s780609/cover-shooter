using System;
using System.Collections.Generic;
using CoverShooter.Art;
using UnityEngine;

namespace CoverShooter.Game
{
    /// <summary>執行時產生 Sprite，同一種只建立一次。</summary>
    public static class ShapeFactory
    {
        private static readonly Dictionary<string, Bitmap> Bitmaps = new Dictionary<string, Bitmap>();
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static readonly Rgb White = new Rgb(1f, 1f, 1f);

        // 基本形狀都是白色、直徑 1 單位，由使用者上色和縮放
        public static Sprite Circle => Shape("circle", 128f, d => d.Circle(0f, 0f, 0.5f, White, true));
        public static Sprite Square => Shape("square", 16f, d => d.Box(0f, 0f, 1.1f, 1.1f, 0f, White, 0f, true));
        public static Sprite Triangle => Shape("triangle", 128f, d => d.Poly(White, 0f, true, -0.45f, -0.4f, 0.45f, -0.4f, 0f, 0.45f));
        public static Sprite Shield => Shape("shield", 128f, d => d.Poly(White, 0f, true, -0.4f, 0.42f, 0.4f, 0.42f, 0.4f, -0.05f, 0f, -0.46f, -0.4f, -0.05f));
        public static Sprite Ring => Shape("ring", 256f, d => d.Ring(0f, 0f, 0.46f, 0.05f, White, true));

        /// <summary>圓角方塊，九宮格拉伸，給介面用。</summary>
        public static Sprite RoundedPanel => Cached("panel", () => ToSprite(
            new Drawing(-0.32f, -0.32f, 0.32f, 0.32f, 0f).Box(0f, 0f, 0.62f, 0.62f, 0.16f, White, 0f, true).Render(100f),
            new Vector4(20f, 20f, 20f, 20f)));

        public static Sprite Figure(string key, Func<Drawing> draw, float pixelsPerUnit) =>
            Cached(key, () => ToSprite(FigureBitmap(key, draw, pixelsPerUnit), Vector4.zero));

        /// <summary>和 Figure 同樣輪廓的全白圖，用來做受擊閃白。</summary>
        public static Sprite FigureWhite(string key, Func<Drawing> draw, float pixelsPerUnit) =>
            Cached(key + "/white", () => ToSprite(FigureBitmap(key, draw, pixelsPerUnit).ToWhite(), Vector4.zero));

        public static Sprite Picture(string key, Func<Bitmap> render) =>
            Cached(key, () => ToSprite(render(), Vector4.zero));

        /// <summary>建立一個只有 SpriteRenderer 的物件。</summary>
        public static SpriteRenderer NewRenderer(string name, Transform parent, Sprite sprite, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static Sprite Shape(string key, float pixelsPerUnit, Func<Drawing, Drawing> draw) =>
            Cached(key, () => ToSprite(draw(new Drawing(-0.5f, -0.5f, 0.5f, 0.5f, 0f)).Render(pixelsPerUnit), Vector4.zero));

        private static Bitmap FigureBitmap(string key, Func<Drawing> draw, float pixelsPerUnit)
        {
            if (!Bitmaps.TryGetValue(key, out Bitmap bitmap))
                Bitmaps[key] = bitmap = draw().Render(pixelsPerUnit);
            return bitmap;
        }

        private static Sprite Cached(string key, Func<Sprite> create)
        {
            if (!Sprites.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                Sprites[key] = sprite = create();
                sprite.name = key;
            }
            return sprite;
        }

        private static Sprite ToSprite(Bitmap bitmap, Vector4 border)
        {
            var texture = new Texture2D(bitmap.Width, bitmap.Height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixelData(bitmap.Rgba, 0);
            texture.Apply(true, true);
            return Sprite.Create(texture, new Rect(0f, 0f, bitmap.Width, bitmap.Height),
                new Vector2(bitmap.PivotX, bitmap.PivotY), bitmap.PixelsPerUnit, 0, SpriteMeshType.FullRect, border);
        }
    }
}
