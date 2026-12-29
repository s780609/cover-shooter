using System;

namespace CoverShooter.Core
{
    /// <summary>主題資料夾裡的 theme.json：告訴遊戲你的背景圖長什麼樣子。</summary>
    [Serializable]
    public class ThemeSettings
    {
        /// <summary>background.png 的牆和地板交界，在圖由上往下的幾成（0 到 1）。</summary>
        public float horizon = BackgroundFit.LandscapeLine;
        /// <summary>background_portrait.png 的交界位置。</summary>
        public float horizonPortrait = BackgroundFit.PortraitLine;
        /// <summary>主題的圖整體調亮多少：1 是原樣，越大越亮，暗的地方亮得最多。</summary>
        public float brighten = 1f;
    }

    /// <summary>把圖調亮的對照表：暗部拉得多、亮部拉得少，純黑和純白不變。</summary>
    public static class Brightness
    {
        public const float Max = 4f;

        public static byte[] Table(float brighten)
        {
            float power = 1f / System.Math.Min(Max, System.Math.Max(1f, brighten));
            var table = new byte[256];
            for (int i = 0; i < 256; i++)
                table[i] = (byte)System.Math.Round(255.0 * System.Math.Pow(i / 255.0, power));
            return table;
        }

        public static bool IsNeeded(float brighten) => brighten > 1.001f;
    }

    /// <summary>背景圖要怎麼擺。</summary>
    public struct BackgroundParts
    {
        /// <summary>要不要拆成牆和地板兩塊；圖本來就對得上時不用拆。</summary>
        public bool Split;
        /// <summary>交界線在遊戲座標的高度。</summary>
        public float LineY;
        /// <summary>牆和地板各自要直向拉長幾倍。</summary>
        public float WallScale, FloorScale;
    }

    /// <summary>
    /// 敵人是從牆和地板的交界走出來的。背景圖的交界不在遊戲要的位置時，
    /// 把圖從交界切成兩塊：牆太高就裁掉上面，地板拉長到剛好鋪到畫面底，交界就對上了。
    /// </summary>
    public static class BackgroundFit
    {
        /// <summary>遊戲要的交界位置（由上往下的比例）：橫式在遊戲座標 y = 2.1，直式在 y = 4。</summary>
        public const float LandscapeLine = 2.4f / 9f;
        public const float PortraitLine = 4f / 16f;

        private const float Tolerance = 0.01f;

        public static BackgroundParts Fit(float imageLine, bool portrait)
        {
            float screenLine = portrait ? PortraitLine : LandscapeLine;
            float height = portrait ? 16f : 9f;
            var parts = new BackgroundParts { LineY = height / 2f - screenLine * height, WallScale = 1f, FloorScale = 1f };
            // 沒填、亂填，或本來就對得上
            if (imageLine <= 0.02f || imageLine >= 0.98f || Math.Abs(imageLine - screenLine) < Tolerance)
                return parts;

            parts.Split = true;
            parts.WallScale = Math.Max(1f, screenLine / imageLine);
            parts.FloorScale = (1f - screenLine) / (1f - imageLine);
            return parts;
        }
    }
}
