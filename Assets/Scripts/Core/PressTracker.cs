namespace CoverShooter.Core
{
    /// <summary>按鈕的點選判定：在同一個按鈕上按下並放開才算。</summary>
    public class PressTracker
    {
        // 一開始當作手指已經按著，必須先放開過才會接受新的按下
        private bool wasPressed = true;

        /// <summary>這次按下是從哪個按鈕開始的，沒有就是 -1。</summary>
        public int PressedOn { get; private set; } = -1;

        /// <summary>hovered 是指標底下的按鈕編號，沒有就是 -1。回傳被點選的按鈕編號，沒有就是 -1。</summary>
        public int Update(bool pressed, int hovered)
        {
            int clicked = -1;
            if (pressed && !wasPressed)
            {
                PressedOn = hovered;
            }
            else if (!pressed)
            {
                if (PressedOn >= 0 && PressedOn == hovered)
                    clicked = hovered;
                PressedOn = -1;
            }
            wasPressed = pressed;
            return clicked;
        }

        /// <summary>換畫面時呼叫，之前的按下全部作廢。</summary>
        public void Reset()
        {
            wasPressed = true;
            PressedOn = -1;
        }
    }
}
