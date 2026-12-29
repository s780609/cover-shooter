namespace CoverShooter.Core
{
    public struct ScreenPoint
    {
        public float X;
        public float Y;
        public float Scale;
    }

    /// <summary>
    /// 假透視：把（橫向位置, 深度）換算成畫面座標。深度 1 最遠，0 在掩體前。
    /// 橫式的畫面是 16 × 9；手機直立時是 9 × 16，敵人從上面走下來、左右收窄，主角和掩體移到畫面底部。
    /// </summary>
    public static class Projection
    {
        private const float NearY = -2f;
        private const float FarY = 2.5f;
        private const float NearScale = 1f;
        private const float FarScale = 0.4f;
        private const float NearSpread = 1f;
        private const float FarSpread = 0.6f;

        private const float PortraitStageY = -3.3f;
        private const float PortraitFarY = 4.4f;
        private const float PortraitNearSpread = 0.64f;
        private const float PortraitFarSpread = 0.4f;

        /// <summary>手機直立。規則和畫面都用同一個形狀，瞄哪裡就打哪裡。</summary>
        public static bool Portrait { get; set; }

        /// <summary>主角和掩體要往下移多少。</summary>
        public static float StageY => Portrait ? PortraitStageY : 0f;

        public static ScreenPoint ToScreen(float x, float depth) => new ScreenPoint
        {
            X = x * Lerp(Portrait ? PortraitNearSpread : NearSpread, Portrait ? PortraitFarSpread : FarSpread, depth),
            Y = Lerp(NearY + StageY, Portrait ? PortraitFarY : FarY, depth),
            Scale = Lerp(NearScale, FarScale, depth),
        };

        private static float Lerp(float near, float far, float depth) => near + (far - near) * depth;
    }
}
