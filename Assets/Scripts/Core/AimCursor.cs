using System;

namespace CoverShooter.Core
{
    /// <summary>
    /// 準星的位置（遊戲座標）。滑鼠直接指到哪裡就是哪裡；
    /// 觸控則像觸控板：手指按在任何地方都可以，拖多少準星就跟著動多少。
    /// </summary>
    public class AimCursor
    {
        private bool touching;
        private float lastX, lastY;

        public float X { get; private set; }
        public float Y { get; private set; }

        /// <summary>回到畫面中間。</summary>
        public void Center() => X = Y = 0f;

        /// <summary>滑鼠用：直接指到這個位置。</summary>
        public void MoveTo(float x, float y, float halfWidth, float halfHeight)
        {
            X = Clamp(x, halfWidth);
            Y = Clamp(y, halfHeight);
        }

        /// <summary>
        /// 觸控用，每次更新呼叫一次。startedNew 表示這次換成一根新按下的手指，
        /// 這時只記住它的位置，準星不動。
        /// </summary>
        public void Drag(bool touching, bool startedNew, float x, float y, float speed, float halfWidth, float halfHeight)
        {
            if (touching && this.touching && !startedNew)
            {
                X = Clamp(X + (x - lastX) * speed, halfWidth);
                Y = Clamp(Y + (y - lastY) * speed, halfHeight);
            }
            this.touching = touching;
            lastX = x;
            lastY = y;
        }

        private static float Clamp(float value, float limit) => Math.Max(-limit, Math.Min(limit, value));
    }
}
