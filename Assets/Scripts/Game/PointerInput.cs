using CoverShooter.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoverShooter.Game
{
    /// <summary>滑鼠與觸控共用的輸入，位置換算成 16 × 9 遊戲座標。</summary>
    public sealed class PointerInput
    {
        private readonly ScreenLayout layout;
        private readonly PointerGate gate = new PointerGate();

        public PointerInput(ScreenLayout layout)
        {
            this.layout = layout;
        }

        public bool Held { get; private set; }
        public bool Inside { get; private set; }
        public Vector2 Position { get; private set; }

        public void Refresh()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                Held = Inside = false;
                return;
            }

            Vector2 pixel = pointer.position.ReadValue();
            Inside = layout.Contains(pixel.x, pixel.y);
            Position = new Vector2(layout.ToGameX(pixel.x), layout.ToGameY(pixel.y));
            Held = gate.Update(pointer.press.isPressed, Inside);
        }

        /// <summary>視窗失去焦點、分頁切走或指標離開頁面：視為放開，要重新按下才算。</summary>
        public void Lose()
        {
            gate.Lose();
            Held = false;
        }
    }
}
