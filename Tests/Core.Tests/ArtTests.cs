using System;
using System.Linq;
using System.Reflection;
using CoverShooter.Art;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class ArtTests
    {
        private static byte Alpha(Bitmap b, float x, float y)
        {
            int px = (int)((x + b.PivotX * b.Width / b.PixelsPerUnit) * b.PixelsPerUnit);
            int py = (int)((y + b.PivotY * b.Height / b.PixelsPerUnit) * b.PixelsPerUnit);
            return b.Rgba[(py * b.Width + px) * 4 + 3];
        }

        [Test]
        public void Drawing_FillsInsideAndLeavesOutsideTransparent()
        {
            Bitmap b = new Drawing(-1f, -1f, 1f, 2f).Box(0.5f, 1f, 0.6f, 0.6f, 0f, new Rgb(1f, 0f, 0f), 0f, true).Render(50f);

            Assert.That(b.Width, Is.EqualTo(100));
            Assert.That(b.Height, Is.EqualTo(150));
            Assert.That(Alpha(b, 0.5f, 1f), Is.EqualTo(255));
            Assert.That(Alpha(b, -0.5f, 1f), Is.EqualTo(0));
            Assert.That(Alpha(b, 0.5f, 0f), Is.EqualTo(0));
        }

        [Test]
        public void EveryFigure_HasContentAndIsNotCutOff()
        {
            foreach (MethodInfo method in typeof(Figures).GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                object[] args = method.GetParameters().Length == 0 ? null : new object[] { 1 };
                Bitmap b = ((Drawing)method.Invoke(null, args)).Render(40f);

                int left = b.Width, bottom = b.Height, right = -1, top = -1;
                for (int y = 0; y < b.Height; y++)
                {
                    for (int x = 0; x < b.Width; x++)
                    {
                        if (b.Rgba[(y * b.Width + x) * 4 + 3] == 0)
                            continue;
                        left = Math.Min(left, x);
                        right = Math.Max(right, x);
                        bottom = Math.Min(bottom, y);
                        top = Math.Max(top, y);
                    }
                }
                Assert.Multiple(() =>
                {
                    Assert.That(right, Is.GreaterThan(left), $"{method.Name} 是空的");
                    Assert.That(left > 0 && bottom > 0 && right < b.Width - 1 && top < b.Height - 1, Is.True,
                        $"{method.Name} 被畫布切掉：左 {left} 下 {bottom} 右 {b.Width - 1 - right} 上 {b.Height - 1 - top}");
                });
            }
        }

        [Test]
        public void BossWeakPoint_MatchesTheDrawnCore()
        {
            BossBalance boss = TestBalance.FromFile().boss;

            Assert.That((boss.weakPointOffsetX, boss.weakPointOffsetY), Is.EqualTo((0f, 1f)), "造型的核心畫在 (0, 1)");
            Assert.That(boss.weakPointRadius, Is.InRange(0.4f, 0.8f), "核心艙的半徑是 0.6");
        }

        [Test]
        public void EverySound_IsAudibleAndEndsSilently()
        {
            MethodInfo[] sounds = typeof(Synth).GetMethods(BindingFlags.Public | BindingFlags.Static);
            Assert.That(sounds, Is.Not.Empty);
            foreach (MethodInfo sound in sounds)
            {
                var samples = (float[])sound.Invoke(null, null);

                Assert.That(samples.All(s => !float.IsNaN(s) && Math.Abs(s) <= 1f), Is.True, sound.Name);
                Assert.That(samples.Max(Math.Abs), Is.GreaterThan(0.2f), sound.Name);
                Assert.That(Math.Abs(samples[0]) + Math.Abs(samples[samples.Length - 1]), Is.LessThan(0.01f), $"{sound.Name} 頭尾不是靜音，會有爆音");
            }
        }

        private static (int r, int g, int b, int a) Pixel(Bitmap bitmap, float x, float y, float left, float bottom)
        {
            int px = (int)((x - left) * bitmap.PixelsPerUnit), py = (int)((y - bottom) * bitmap.PixelsPerUnit);
            int i = (py * bitmap.Width + px) * 4;
            return (bitmap.Rgba[i], bitmap.Rgba[i + 1], bitmap.Rgba[i + 2], bitmap.Rgba[i + 3]);
        }

        [Test]
        public void Rim_LightsTheEdgeFacingTheLight_AndLeavesTheMiddleAndTheFarSideDark()
        {
            var black = new Rgb(0f, 0f, 0f);
            // 光從正上方來，背光側完全不亮
            Bitmap bitmap = new Drawing(-1f, -1f, 1f, 1f, 0f)
                .Circle(0f, 0f, 0.6f, black, true)
                .Rim(new Rgb(1f, 1f, 1f), 0.1f, 0f, 1f, 0f)
                .Render(100f);

            Assert.That(Pixel(bitmap, 0f, 0.57f, -1f, -1f).r, Is.GreaterThan(150), "朝光的邊緣要亮");
            Assert.That(Pixel(bitmap, 0f, 0f, -1f, -1f).r, Is.EqualTo(0), "中間不受影響");
            Assert.That(Pixel(bitmap, 0f, -0.57f, -1f, -1f).r, Is.EqualTo(0), "背光的邊緣不亮");
            Assert.That(Pixel(bitmap, 0f, 0.57f, -1f, -1f).a, Is.EqualTo(255), "亮邊不改變透明度");
        }

        [Test]
        public void Rim_DoesNotTouchShapesDrawnAfterIt()
        {
            var black = new Rgb(0f, 0f, 0f);
            Bitmap bitmap = new Drawing(-1f, -1f, 1f, 1f, 0f)
                .Circle(0f, 0f, 0.6f, black, true)
                .Rim(new Rgb(1f, 1f, 1f), 0.1f, 0f, 1f, 0f)
                .Circle(0f, 0.57f, 0.1f, new Rgb(1f, 0f, 0f), true)
                .Render(100f);

            (int r, int g, int b, int a) pixel = Pixel(bitmap, 0f, 0.57f, -1f, -1f);
            Assert.That((pixel.r, pixel.g, pixel.b), Is.EqualTo((255, 0, 0)));
        }

        [Test]
        public void Glow_FadesOutAroundTheShape()
        {
            Bitmap bitmap = new Drawing(-1f, -1f, 1f, 1f, 0f)
                .Circle(0f, 0f, 0.2f, new Rgb(1f, 0.5f, 0f), true).Glow(0.4f, 0.6f)
                .Render(100f);

            (int r, int g, int b, int a) near = Pixel(bitmap, 0.25f, 0f, -1f, -1f);
            (int r, int g, int b, int a) far = Pixel(bitmap, 0.5f, 0f, -1f, -1f);
            Assert.That(Pixel(bitmap, 0f, 0f, -1f, -1f).a, Is.EqualTo(255), "形狀本身不透明");
            Assert.That(near.a, Is.InRange(60, 160), "形狀外面是半透明的光暈");
            Assert.That(far.a, Is.InRange(1, near.a - 1), "越遠越淡");
            Assert.That(Pixel(bitmap, 0.7f, 0f, -1f, -1f).a, Is.EqualTo(0), "超出範圍就沒有了");
            Assert.That((near.r, near.g, near.b), Is.EqualTo((255, 128, 0)), "光暈是形狀的顏色，不會混到底色");
        }
    }
}
