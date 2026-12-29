namespace CoverShooter.Core
{
    public struct ScreenPoint
    {
        public float X;
        public float Y;
        public float Scale;
    }

    /// <summary>假透視：把（橫向位置, 深度）換算成 16 × 9 畫面座標。深度 1 最遠，0 在掩體前。</summary>
    public static class Projection
    {
        private const float NearY = -2f;
        private const float FarY = 2.5f;
        private const float NearScale = 1f;
        private const float FarScale = 0.4f;
        private const float NearSpread = 1f;
        private const float FarSpread = 0.6f;

        public static ScreenPoint ToScreen(float x, float depth) => new ScreenPoint
        {
            X = x * Lerp(NearSpread, FarSpread, depth),
            Y = Lerp(NearY, FarY, depth),
            Scale = Lerp(NearScale, FarScale, depth),
        };

        private static float Lerp(float near, float far, float depth) => near + (far - near) * depth;
    }
}
