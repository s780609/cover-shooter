using System;
using System.Collections.Generic;

namespace CoverShooter.Art
{
    public struct Rgb
    {
        public float R, G, B;

        public Rgb(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static Rgb Hex(int value) =>
            new Rgb(((value >> 16) & 255) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f);

        /// <summary>amount 大於 0 變亮，小於 0 變暗。</summary>
        public Rgb Shade(float amount)
        {
            float target = amount > 0f ? 1f : 0f;
            float t = Math.Abs(amount);
            return new Rgb(R + (target - R) * t, G + (target - G) * t, B + (target - B) * t);
        }
    }

    /// <summary>畫好的圖：RGBA，由下往上逐列排列（和 Unity 的 Texture2D 相同）。</summary>
    public sealed class Bitmap
    {
        public int Width;
        public int Height;
        public float PixelsPerUnit;
        /// <summary>原點 (0,0) 在圖上的位置，0..1。</summary>
        public float PivotX;
        public float PivotY;
        public byte[] Rgba;

        /// <summary>同樣輪廓的全白版本，疊在上面就是受擊閃白。</summary>
        public Bitmap ToWhite()
        {
            var white = new byte[Rgba.Length];
            for (int i = 0; i < white.Length; i += 4)
            {
                white[i] = white[i + 1] = white[i + 2] = 255;
                white[i + 3] = Rgba[i + 3];
            }
            return new Bitmap { Width = Width, Height = Height, PixelsPerUnit = PixelsPerUnit, PivotX = PivotX, PivotY = PivotY, Rgba = white };
        }
    }

    /// <summary>
    /// 用簡單形狀疊出一張圖。座標單位等於遊戲單位，y 向上，後加的形狀在上層。
    /// 每個形狀上緣較亮、下緣較暗，整張圖外圍有一圈深色描邊。
    /// </summary>
    public sealed class Drawing
    {
        private const float DefaultOutline = 0.045f;
        private static readonly Rgb OutlineColor = Rgb.Hex(0x10131f);

        private readonly List<Part> parts = new List<Part>();
        private readonly List<RimLight> rims = new List<RimLight>();
        private readonly float left, bottom, right, top, outline;

        /// <summary>指定畫布範圍（遊戲單位）。</summary>
        public Drawing(float left, float bottom, float right, float top, float outline = DefaultOutline)
        {
            this.outline = outline;
            this.left = left;
            this.bottom = bottom;
            this.right = right;
            this.top = top;
        }

        public Drawing Box(float x, float y, float width, float height, float radius, Rgb color, float degrees = 0f, bool flat = false)
        {
            float a = degrees * (float)Math.PI / 180f;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            float hw = width / 2f - radius, hh = height / 2f - radius;
            float extent = (float)Math.Sqrt(width * width + height * height) / 2f;
            return Add(x - extent, y - extent, x + extent, y + extent, color, flat, (px, py) =>
            {
                float dx = px - x, dy = py - y;
                float lx = Math.Abs(dx * cos + dy * sin) - hw;
                float ly = Math.Abs(-dx * sin + dy * cos) - hh;
                float ox = Math.Max(lx, 0f), oy = Math.Max(ly, 0f);
                return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(lx, ly), 0f) - radius;
            });
        }

        public Drawing Circle(float x, float y, float radius, Rgb color, bool flat = false) =>
            Add(x - radius, y - radius, x + radius, y + radius, color, flat,
                (px, py) => (float)Math.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) - radius);

        public Drawing Ring(float x, float y, float radius, float width, Rgb color, bool flat = false) =>
            Add(x - radius - width, y - radius - width, x + radius + width, y + radius + width, color, flat,
                (px, py) => Math.Abs((float)Math.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) - radius) - width / 2f);

        /// <summary>兩端圓頭的線段。</summary>
        public Drawing Line(float x1, float y1, float x2, float y2, float width, Rgb color, bool flat = false)
        {
            float r = width / 2f;
            return Add(Math.Min(x1, x2) - r, Math.Min(y1, y2) - r, Math.Max(x1, x2) + r, Math.Max(y1, y2) + r, color, flat,
                (px, py) => SegmentDistance(px, py, x1, y1, x2, y2) - r);
        }

        /// <summary>多邊形，points 依序是 x, y, x, y…；round 是圓角半徑（往外擴）。</summary>
        public Drawing Poly(Rgb color, float round, bool flat, params float[] points)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < points.Length; i += 2)
            {
                x0 = Math.Min(x0, points[i]);
                x1 = Math.Max(x1, points[i]);
                y0 = Math.Min(y0, points[i + 1]);
                y1 = Math.Max(y1, points[i + 1]);
            }
            return Add(x0 - round, y0 - round, x1 + round, y1 + round, color, flat,
                (px, py) => PolygonDistance(points, px, py) - round);
        }

        /// <summary>
        /// 輪廓光：替目前為止畫的所有形狀合起來的外緣，朝光源那一側描上一道亮邊。
        /// (lightX, lightY) 是光從哪個方向來；wrap 越大，背光那一側也越亮（1 表示整圈都亮）。
        /// 之後再畫的形狀會蓋在亮邊上面。
        /// </summary>
        public Drawing Rim(Rgb color, float width, float lightX, float lightY, float wrap = 0.15f)
        {
            float length = (float)Math.Sqrt(lightX * lightX + lightY * lightY);
            rims.Add(new RimLight { Count = parts.Count, Color = color, Width = width, X = lightX / length, Y = lightY / length, Wrap = wrap });
            return this;
        }

        /// <summary>讓剛畫的那個形狀發光：往外 radius 的範圍內有一圈漸淡的光暈。</summary>
        public Drawing Glow(float radius, float strength = 0.55f)
        {
            Part part = parts[parts.Count - 1];
            part.Glow = radius;
            part.GlowStrength = strength;
            return this;
        }

        /// <summary>左右對稱地畫兩次；side 是 -1 或 1，要由呼叫者乘到 x 上。</summary>
        public Drawing Mirror(Action<Drawing, float> draw)
        {
            draw(this, -1f);
            draw(this, 1f);
            return this;
        }

        public Bitmap Render(float pixelsPerUnit)
        {
            int width = (int)Math.Ceiling((right - left) * pixelsPerUnit);
            int height = (int)Math.Ceiling((top - bottom) * pixelsPerUnit);
            var rgb = new Rgb[width * height];
            var alpha = new float[width * height];
            // 透明處也填描邊色，縮放取樣時邊緣才不會出現雜色
            for (int i = 0; i < rgb.Length; i++)
                rgb[i] = OutlineColor;

            if (outline > 0f)
                foreach (Part part in parts)
                    Paint(part, outline, true, pixelsPerUnit, width, height, rgb, alpha);
            for (int i = 0; i <= parts.Count; i++)
            {
                foreach (RimLight rim in rims)
                {
                    if (rim.Count == i)
                        PaintRim(rim, pixelsPerUnit, width, height, rgb, alpha);
                }
                if (i == parts.Count)
                    break;
                if (parts[i].Glow > 0f)
                    PaintGlow(parts[i], pixelsPerUnit, width, height, rgb, alpha);
                Paint(parts[i], 0f, false, pixelsPerUnit, width, height, rgb, alpha);
            }

            var bytes = new byte[width * height * 4];
            for (int i = 0; i < rgb.Length; i++)
            {
                bytes[i * 4] = ToByte(rgb[i].R);
                bytes[i * 4 + 1] = ToByte(rgb[i].G);
                bytes[i * 4 + 2] = ToByte(rgb[i].B);
                bytes[i * 4 + 3] = ToByte(alpha[i]);
            }
            return new Bitmap
            {
                Width = width,
                Height = height,
                PixelsPerUnit = pixelsPerUnit,
                PivotX = -left / (right - left),
                PivotY = -bottom / (top - bottom),
                Rgba = bytes,
            };
        }

        private Drawing Add(float x0, float y0, float x1, float y1, Rgb color, bool flat, Func<float, float, float> distance)
        {
            parts.Add(new Part { X0 = x0, Y0 = y0, X1 = x1, Y1 = y1, Color = color, Flat = flat, Distance = distance });
            return this;
        }

        private void Paint(Part part, float grow, bool isOutline, float ppu, int width, int height, Rgb[] rgb, float[] alpha)
        {
            float margin = grow + 1f / ppu;
            int fromX = Math.Max(0, (int)((part.X0 - margin - left) * ppu));
            int toX = Math.Min(width - 1, (int)((part.X1 + margin - left) * ppu) + 1);
            int fromY = Math.Max(0, (int)((part.Y0 - margin - bottom) * ppu));
            int toY = Math.Min(height - 1, (int)((part.Y1 + margin - bottom) * ppu) + 1);

            for (int y = fromY; y <= toY; y++)
            {
                float py = bottom + (y + 0.5f) / ppu;
                float t = Clamp01((py - part.Y0) / (part.Y1 - part.Y0));
                Rgb color = isOutline ? OutlineColor : part.Flat ? part.Color : part.Color.Shade(-0.26f + 0.38f * t);
                for (int x = fromX; x <= toX; x++)
                {
                    float px = left + (x + 0.5f) / ppu;
                    float cover = Clamp01(0.5f - (part.Distance(px, py) - grow) * ppu);
                    if (cover <= 0f)
                        continue;
                    int i = y * width + x;
                    Rgb under = rgb[i];
                    rgb[i] = new Rgb(under.R + (color.R - under.R) * cover, under.G + (color.G - under.G) * cover, under.B + (color.B - under.B) * cover);
                    alpha[i] += (1f - alpha[i]) * cover;
                }
            }
        }

        private void PaintRim(RimLight rim, float ppu, int width, int height, Rgb[] rgb, float[] alpha)
        {
            float step = 1f / ppu;
            for (int y = 0; y < height; y++)
            {
                float py = bottom + (y + 0.5f) / ppu;
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    if (alpha[i] <= 0f)
                        continue;
                    float px = left + (x + 0.5f) / ppu;
                    float distance = Union(rim.Count, px, py);
                    if (distance > 0f || distance < -rim.Width)
                        continue;
                    // 形狀往外的方向：距離增加最快的方向
                    float nx = Union(rim.Count, px + step, py) - Union(rim.Count, px - step, py);
                    float ny = Union(rim.Count, px, py + step) - Union(rim.Count, px, py - step);
                    float length = (float)Math.Sqrt(nx * nx + ny * ny);
                    if (length <= 0f)
                        continue;
                    float facing = Clamp01(((nx * rim.X + ny * rim.Y) / length + rim.Wrap) / (0.45f + rim.Wrap));
                    float edge = Clamp01(1.25f + 1.25f * distance / rim.Width);
                    float amount = facing * edge;
                    Rgb under = rgb[i];
                    rgb[i] = new Rgb(under.R + (rim.Color.R - under.R) * amount, under.G + (rim.Color.G - under.G) * amount, under.B + (rim.Color.B - under.B) * amount);
                }
            }
        }

        /// <summary>前 count 個形狀合起來的距離。</summary>
        private float Union(int count, float px, float py)
        {
            float distance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Part part = parts[i];
                // 離這個形狀的範圍已經比目前的答案還遠，就不用算了
                float outside = Math.Max(Math.Max(part.X0 - px, px - part.X1), Math.Max(part.Y0 - py, py - part.Y1));
                if (outside < distance)
                    distance = Math.Min(distance, part.Distance(px, py));
            }
            return distance;
        }

        private void PaintGlow(Part part, float ppu, int width, int height, Rgb[] rgb, float[] alpha)
        {
            int fromX = Math.Max(0, (int)((part.X0 - part.Glow - left) * ppu));
            int toX = Math.Min(width - 1, (int)((part.X1 + part.Glow - left) * ppu) + 1);
            int fromY = Math.Max(0, (int)((part.Y0 - part.Glow - bottom) * ppu));
            int toY = Math.Min(height - 1, (int)((part.Y1 + part.Glow - bottom) * ppu) + 1);
            for (int y = fromY; y <= toY; y++)
            {
                float py = bottom + (y + 0.5f) / ppu;
                for (int x = fromX; x <= toX; x++)
                {
                    float fade = 1f - Clamp01(part.Distance(left + (x + 0.5f) / ppu, py) / part.Glow);
                    float cover = part.GlowStrength * fade * fade;
                    if (cover <= 0f)
                        continue;
                    int i = y * width + x;
                    Rgb under = rgb[i];
                    // 底下是透明的地方直接用光的顏色，才不會混到預設的深色
                    float mix = alpha[i] <= 0f ? 1f : cover / (cover + alpha[i] * (1f - cover));
                    rgb[i] = new Rgb(under.R + (part.Color.R - under.R) * mix, under.G + (part.Color.G - under.G) * mix, under.B + (part.Color.B - under.B) * mix);
                    alpha[i] += (1f - alpha[i]) * cover;
                }
            }
        }

        private static float SegmentDistance(float px, float py, float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1, dy = y2 - y1;
            float length = dx * dx + dy * dy;
            float t = length <= 0f ? 0f : Clamp01(((px - x1) * dx + (py - y1) * dy) / length);
            float ox = px - x1 - dx * t, oy = py - y1 - dy * t;
            return (float)Math.Sqrt(ox * ox + oy * oy);
        }

        private static float PolygonDistance(float[] p, float px, float py)
        {
            float distance = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
            {
                distance = Math.Min(distance, SegmentDistance(px, py, p[j], p[j + 1], p[i], p[i + 1]));
                if (p[i + 1] > py != p[j + 1] > py && px < (p[j] - p[i]) * (py - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i])
                    inside = !inside;
            }
            return inside ? -distance : distance;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        private static byte ToByte(float value) => (byte)(Clamp01(value) * 255f + 0.5f);

        private sealed class Part
        {
            public float X0, Y0, X1, Y1;
            public Rgb Color;
            public bool Flat;
            public float Glow, GlowStrength;
            public Func<float, float, float> Distance;
        }

        private sealed class RimLight
        {
            public int Count;
            public Rgb Color;
            public float Width, X, Y, Wrap;
        }
    }
}
