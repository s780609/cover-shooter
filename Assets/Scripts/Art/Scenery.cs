using System;

namespace CoverShooter.Art
{
    /// <summary>背景與全畫面效果圖，都是 16 × 9 單位。</summary>
    public static class Scenery
    {
        private const float HalfWidth = 8f;
        private const float HalfHeight = 4.5f;

        /// <summary>入夜的工地：天空、大樓剪影、塔式起重機、有透視線的地面。橫式 16 × 9，直式 9 × 16。</summary>
        public static Bitmap Background(float pixelsPerUnit, bool portrait = false)
        {
            // 直式：左右收窄、地平線在由上往下四分之一的地方
            float halfWidth = portrait ? HalfHeight : HalfWidth, halfHeight = portrait ? HalfWidth : HalfHeight;
            float horizon = portrait ? 4f : 2.1f, narrow = halfWidth / HalfWidth;
            Rgb far = Rgb.Hex(0x27365c);
            Rgb near = Rgb.Hex(0x1b2645);
            Rgb window = Rgb.Hex(0xf0c36a);
            Rgb seam = Rgb.Hex(0x46547a);
            var d = new Drawing(-halfWidth, -halfHeight, halfWidth, halfHeight, 0f);

            // 月亮
            Rgb moon = Rgb.Hex(0xefe0c0);
            float moonX = 5.2f * narrow, moonY = horizon + 1.55f;
            d.Circle(moonX, moonY, 0.36f, moon, true)
                .Circle(moonX - 0.12f, moonY + 0.09f, 0.08f, moon.Shade(-0.12f), true)
                .Circle(moonX + 0.1f, moonY - 0.1f, 0.06f, moon.Shade(-0.12f), true)
                .Circle(moonX + 0.12f, moonY + 0.15f, 0.04f, moon.Shade(-0.12f), true);

            // 起重機
            Crane(d, far, -4.6f * narrow, horizon, horizon + 1.8f, 1f);
            Crane(d, far, 2.7f * narrow, horizon, horizon + 1.4f, -1f);

            // 遠近兩排大樓
            float[] farBlocks = { -8f, 1.3f, 0.9f, -6.4f, 1f, 1.3f, -3.6f, 1.4f, 0.8f, -1.6f, 1f, 1.25f, 0.6f, 1.6f, 0.7f, 3.8f, 1f, 1.2f, 6.2f, 1.6f, 0.95f };
            for (int i = 0; i < farBlocks.Length; i += 3)
            {
                float x = farBlocks[i] * narrow, w = farBlocks[i + 1] * narrow;
                d.Box(x + w / 2f, horizon + farBlocks[i + 2] / 2f, w, farBlocks[i + 2], 0f, far, 0f, true);
            }
            float[] nearBlocks = { -7.4f, 1.6f, 0.6f, -5f, 1.2f, 0.85f, -2.6f, 1.7f, 0.45f, -0.4f, 0.9f, 0.75f, 1.9f, 1.4f, 0.55f, 4.7f, 1.7f, 0.7f, 7f, 1.1f, 0.5f };
            for (int i = 0; i < nearBlocks.Length; i += 3)
            {
                float x = nearBlocks[i] * narrow, w = nearBlocks[i + 1] * narrow, h = nearBlocks[i + 2];
                d.Box(x + w / 2f, horizon + h / 2f, w, h, 0f, near, 0f, true);
                // 一格一格的窗戶，只有部分亮著
                int columns = Math.Max(1, (int)(w / 0.26f)), rows = (int)(h / 0.2f);
                for (int row = 0; row < rows; row++)
                    for (int column = 0; column < columns; column++)
                        if ((row * 7 + column * 5 + i) % 4 == 0)
                            d.Box(x + w * (column + 0.5f) / columns, horizon + h * (row + 0.5f) / rows, 0.09f, 0.07f, 0f, window.Shade(-0.45f), 0f, true);
            }

            // 地面：往地平線收攏的接縫，越近間隔越大
            float floor = horizon + halfHeight;
            for (int i = -9; i <= 9; i++)
                d.Line(i * 0.9f * narrow, horizon, i * 3.6f * narrow, -halfHeight, 0.025f, seam, true);
            foreach (float t in new[] { 0.053f, 0.136f, 0.265f, 0.455f, 0.727f })
                d.Line(-halfWidth, horizon - floor * t, halfWidth, horizon - floor * t, 0.025f, seam, true);
            d.Box(0f, horizon, halfWidth * 2f, 0.06f, 0f, Rgb.Hex(0x3b4a70), 0f, true);

            Bitmap bitmap = d.Render(pixelsPerUnit);
            FillBehind(bitmap, halfHeight, horizon);
            return bitmap;
        }

        /// <summary>中間透明、邊緣漸濃的白色邊框，由畫面層上色。</summary>
        public static Bitmap Vignette(float pixelsPerUnit)
        {
            int width = (int)(HalfWidth * 2f * pixelsPerUnit), height = (int)(HalfHeight * 2f * pixelsPerUnit);
            var rgba = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Math.Abs((x + 0.5f) / width * 2f - 1f), dy = Math.Abs((y + 0.5f) / height * 2f - 1f);
                    float edge = Math.Min(1f, (float)Math.Pow(Math.Pow(dx, 5) + Math.Pow(dy, 5), 0.2));
                    float a = Math.Max(0f, (edge - 0.6f) / 0.4f);
                    int i = (y * width + x) * 4;
                    rgba[i] = rgba[i + 1] = rgba[i + 2] = 255;
                    rgba[i + 3] = (byte)(a * a * 255f);
                }
            }
            return new Bitmap { Width = width, Height = height, PixelsPerUnit = pixelsPerUnit, PivotX = 0.5f, PivotY = 0.5f, Rgba = rgba };
        }

        private static void Crane(Drawing d, Rgb color, float x, float ground, float top, float side)
        {
            d.Line(x, ground, x, top, 0.07f, color, true)
                .Line(x - side * 0.7f, top - 0.25f, x + side * 2.2f, top - 0.25f, 0.06f, color, true)
                .Line(x, top, x + side * 2.1f, top - 0.25f, 0.025f, color, true)
                .Line(x, top, x - side * 0.65f, top - 0.25f, 0.025f, color, true)
                .Line(x + side * 1.6f, top - 0.25f, x + side * 1.6f, top - 0.9f, 0.02f, color, true)
                .Box(x - side * 0.6f, top - 0.35f, 0.3f, 0.2f, 0f, color, 0f, true)
                .Circle(x, top + 0.03f, 0.05f, Rgb.Hex(0xff4d5e), true);
        }

        /// <summary>把天空與地面的漸層墊在圖的後面。</summary>
        private static void FillBehind(Bitmap bitmap, float halfHeight, float horizon)
        {
            Rgb skyTop = Rgb.Hex(0x0d1429), skyBottom = Rgb.Hex(0x4a4570);
            Rgb floorTop = Rgb.Hex(0x232d49), floorBottom = Rgb.Hex(0x3a4560);
            for (int y = 0; y < bitmap.Height; y++)
            {
                float gameY = (y + 0.5f) / bitmap.PixelsPerUnit - halfHeight;
                Rgb back = gameY >= horizon
                    ? Mix(skyBottom, skyTop, (gameY - horizon) / (halfHeight - horizon))
                    : Mix(floorBottom, floorTop, (gameY + halfHeight) / (horizon + halfHeight));
                for (int x = 0; x < bitmap.Width; x++)
                {
                    int i = (y * bitmap.Width + x) * 4;
                    float a = bitmap.Rgba[i + 3] / 255f;
                    bitmap.Rgba[i] = Blend(back.R, bitmap.Rgba[i], a);
                    bitmap.Rgba[i + 1] = Blend(back.G, bitmap.Rgba[i + 1], a);
                    bitmap.Rgba[i + 2] = Blend(back.B, bitmap.Rgba[i + 2], a);
                    bitmap.Rgba[i + 3] = 255;
                }
            }
        }

        private static Rgb Mix(Rgb a, Rgb b, float t) => new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);

        private static byte Blend(float back, byte front, float a) => (byte)(back * 255f * (1f - a) + front * a + 0.5f);
    }
}
