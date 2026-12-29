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
    }
}
