using System;
using System.Collections.Generic;
using CoverShooter.Core;
using UnityEngine;

namespace CoverShooter.Game
{
    /// <summary>讀 Assets/Resources/Themes/casino 裡的 PNG；沒放那張圖就用程式畫的代替。</summary>
    public static class ThemeArt
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        /// <summary>有沒有放這張 PNG。</summary>
        public static bool Has(ThemeImage image) => Load(image) != null;

        /// <summary>這張圖；沒有 PNG 時回傳 fallback 的結果（fallback 可以是 null）。</summary>
        public static Sprite Get(ThemeImage image, Func<Sprite> fallback = null)
        {
            Texture2D texture = Load(image);
            if (texture == null)
                return fallback == null ? null : fallback();
            return Cached(image.Name, () => ToSprite(texture, image));
        }

        /// <summary>同樣輪廓的全白圖，用來做受擊閃白。</summary>
        public static Sprite GetWhite(ThemeImage image, Func<Sprite> fallback)
        {
            Texture2D texture = Load(image);
            if (texture == null)
                return fallback();
            return Cached(image.Name + "/white", () =>
            {
                Color32[] pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(255, 255, 255, pixels[i].a);
                var white = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, true)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
                white.SetPixels32(pixels);
                white.Apply(true, true);
                return ToSprite(white, image);
            });
        }

        private static Texture2D Load(ThemeImage image) => Resources.Load<Texture2D>(ThemeImages.Folder + "/" + image.Name);

        private static Sprite ToSprite(Texture2D texture, ThemeImage image) =>
            Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(image.PivotX, image.PivotY),
                texture.height / image.Height, 0, SpriteMeshType.FullRect, Vector4.zero);

        private static Sprite Cached(string key, Func<Sprite> create)
        {
            if (!Sprites.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                Sprites[key] = sprite = create();
                sprite.name = key;
            }
            return sprite;
        }
    }
}
