using System;

namespace CoverShooter.Art
{
    /// <summary>強化卡的圖示，名稱等於 Upgrades 的 Id。</summary>
    public static class Icons
    {
        private static readonly Rgb Yellow = Rgb.Hex(0xffc94a);
        private static readonly Rgb Blue = Rgb.Hex(0x5bc8ff);
        private static readonly Rgb Green = Rgb.Hex(0x5fd38a);
        private static readonly Rgb Red = Rgb.Hex(0xff5f6d);
        private static readonly Rgb Grey = Rgb.Hex(0xb4bac6);
        private static readonly Rgb White = Rgb.Hex(0xf2f4f8);

        /// <summary>沒有專屬圖示的強化會用一顆星星代替。</summary>
        public static Drawing Upgrade(string id)
        {
            var d = new Drawing(-0.7f, -0.7f, 0.7f, 0.7f);
            switch (id)
            {
                case "damage":
                    return Bullet(d, 0f, 1f);
                case "fireRate":
                    return Bullet(Bullet(Bullet(d, -0.36f, 0.72f), 0f, 0.72f), 0.36f, 0.72f);
                case "magazine":
                    return d.Box(0f, 0f, 0.62f, 1.05f, 0.1f, Blue)
                        .Box(0f, 0.28f, 0.4f, 0.1f, 0.05f, Yellow, 0f, true)
                        .Box(0f, 0.08f, 0.4f, 0.1f, 0.05f, Yellow, 0f, true)
                        .Box(0f, -0.12f, 0.4f, 0.1f, 0.05f, Yellow, 0f, true)
                        .Box(0f, -0.48f, 0.76f, 0.14f, 0.04f, Grey);
                case "reload":
                    return d.Ring(0f, 0f, 0.42f, 0.17f, Blue)
                        .Poly(White, 0.02f, false, 0.22f, 0.06f, 0.62f, 0.06f, 0.42f, -0.28f)
                        .Poly(White, 0.02f, false, -0.22f, -0.06f, -0.62f, -0.06f, -0.42f, 0.28f);
                case "pierce":
                    return d.Box(-0.18f, 0f, 0.12f, 0.95f, 0.04f, Grey)
                        .Box(0.16f, 0f, 0.12f, 0.95f, 0.04f, Grey)
                        .Line(-0.55f, 0f, 0.35f, 0f, 0.13f, Yellow)
                        .Poly(Yellow, 0.02f, false, 0.32f, 0.2f, 0.32f, -0.2f, 0.6f, 0f);
                case "repair":
                    return d.Poly(Grey, 0.04f, false, -0.55f, -0.45f, -0.46f, 0.3f, 0.46f, 0.3f, 0.55f, -0.45f)
                        .Box(0f, 0.02f, 0.16f, 0.5f, 0.03f, Green)
                        .Box(0f, 0.02f, 0.5f, 0.16f, 0.03f, Green);
                case "heal":
                    return d.Box(0f, 0f, 1.1f, 0.9f, 0.16f, White)
                        .Box(0f, 0f, 0.2f, 0.6f, 0.03f, Red)
                        .Box(0f, 0f, 0.6f, 0.2f, 0.03f, Red);
                default:
                    return Star(d);
            }
        }

        private static Drawing Bullet(Drawing d, float x, float scale) => d
            .Poly(Yellow, 0.02f, false,
                x - 0.2f * scale, 0f, x - 0.17f * scale, 0.3f * scale, x, 0.58f * scale, x + 0.17f * scale, 0.3f * scale, x + 0.2f * scale, 0f)
            .Box(x, -0.26f * scale, 0.44f * scale, 0.52f * scale, 0.05f, Rgb.Hex(0xd98a2b))
            .Box(x, -0.5f * scale, 0.52f * scale, 0.1f * scale, 0.02f, Rgb.Hex(0x8c5a1e));

        private static Drawing Star(Drawing d)
        {
            var points = new float[20];
            for (int i = 0; i < 10; i++)
            {
                double angle = Math.PI / 2.0 + i * Math.PI / 5.0;
                float radius = i % 2 == 0 ? 0.55f : 0.24f;
                points[i * 2] = (float)Math.Cos(angle) * radius;
                points[i * 2 + 1] = (float)Math.Sin(angle) * radius;
            }
            return d.Poly(Yellow, 0.03f, false, points);
        }
    }
}
