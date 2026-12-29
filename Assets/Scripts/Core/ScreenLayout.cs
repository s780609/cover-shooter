using System;

namespace CoverShooter.Core
{
    /// <summary>畫面配置：橫式固定 16:9，直式固定 9:16，多出來的地方留黑邊；以及螢幕像素與遊戲座標的換算。</summary>
    public class ScreenLayout
    {
        private const float LongSide = 16f;
        private const float ShortSide = 9f;

        private float width = LongSide;
        private float height = ShortSide;

        /// <summary>遊戲畫面的寬和高（遊戲單位），直式時對調。</summary>
        public float GameWidth => IsPortrait ? ShortSide : LongSide;
        public float GameHeight => IsPortrait ? LongSide : ShortSide;

        /// <summary>手機直拿。</summary>
        public bool IsPortrait => height > width;

        // 遊戲畫面占整個視窗的範圍，0..1
        public float ViewX => (1f - ViewWidth) / 2f;
        public float ViewY => (1f - ViewHeight) / 2f;
        public float ViewWidth => Math.Min(1f, height * GameWidth / GameHeight / width);
        public float ViewHeight => Math.Min(1f, width * GameHeight / GameWidth / height);

        public void Resize(float screenWidth, float screenHeight)
        {
            width = Math.Max(1f, screenWidth);
            height = Math.Max(1f, screenHeight);
        }

        /// <summary>像素座標是否還在視窗裡（黑邊也算）。</summary>
        public bool Contains(float x, float y) => x >= 0f && y >= 0f && x <= width && y <= height;

        public float ToGameX(float x) => ToGame(x / width, ViewX, ViewWidth, GameWidth);

        public float ToGameY(float y) => ToGame(y / height, ViewY, ViewHeight, GameHeight);

        private static float ToGame(float position, float viewStart, float viewSize, float gameSize)
        {
            float t = Math.Max(0f, Math.Min(1f, (position - viewStart) / viewSize));
            return (t - 0.5f) * gameSize;
        }
    }
}
