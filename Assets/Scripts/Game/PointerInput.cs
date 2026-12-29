using System.Collections.Generic;
using CoverShooter.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CoverShooter.Game
{
    /// <summary>
    /// 滑鼠與觸控共用的輸入，位置換算成遊戲座標。
    /// Position 是指標真正的位置（按按鈕用），Aim 是準星：滑鼠兩者相同，觸控則是拖多少動多少。
    /// </summary>
    public sealed class PointerInput
    {
        private readonly ScreenLayout layout;
        private readonly PointerGate gate = new PointerGate();
        private readonly TouchPicker picker = new TouchPicker();
        private readonly List<TouchPoint> touches = new List<TouchPoint>();
        private readonly AimCursor cursor = new AimCursor();
        private readonly float touchAimSpeed;

        public PointerInput(ScreenLayout layout, float touchAimSpeed)
        {
            this.layout = layout;
            this.touchAimSpeed = touchAimSpeed;
        }

        public bool Held { get; private set; }
        public bool Inside { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Aim => new Vector2(cursor.X, cursor.Y);

        /// <summary>準星回到畫面中間（滑鼠下一次更新就會移回游標的位置）。</summary>
        public void CenterAim() => cursor.Center();

        public void Refresh()
        {
            Pointer pointer = Pointer.current;
            if (pointer is Touchscreen screen)
                RefreshTouch(screen);
            else if (pointer != null)
            {
                Apply(IsDown(pointer.press), pointer.position.ReadValue());
                cursor.MoveTo(Position.x, Position.y, ScreenLayout.GameWidth / 2f, ScreenLayout.GameHeight / 2f);
            }
            else
                Held = Inside = false;
        }

        /// <summary>視窗失去焦點、分頁切走或指標離開頁面：視為放開，要重新按下才算。</summary>
        public void Lose()
        {
            gate.Lose();
            Held = false;
        }

        private void RefreshTouch(Touchscreen screen)
        {
            // 不能用 primaryTouch：第一根手指放開後，只要還有別的手指在，它就會一直算按著
            touches.Clear();
            foreach (TouchControl touch in screen.touches)
            {
                if (!IsDown(touch.press))
                    continue;
                Vector2 pixel = touch.position.ReadValue();
                touches.Add(new TouchPoint { Id = touch.touchId.ReadValue(), X = pixel.x, Y = pixel.y });
            }
            picker.Update(touches);
            // 換了新手指就等於重新按下，之前滑出畫面的限制作廢
            if (picker.StartedNew)
                gate.Update(false, true);
            Apply(picker.Pressed, new Vector2(picker.X, picker.Y));
            cursor.Drag(picker.Pressed, picker.StartedNew, Position.x, Position.y, touchAimSpeed,
                ScreenLayout.GameWidth / 2f, ScreenLayout.GameHeight / 2f);
        }

        private void Apply(bool pressed, Vector2 pixel)
        {
            Inside = layout.Contains(pixel.x, pixel.y);
            Position = new Vector2(layout.ToGameX(pixel.x), layout.ToGameY(pixel.y));
            Held = gate.Update(pressed, Inside);
        }

        /// <summary>按下和放開可能擠在同一次更新（觸控板輕點、畫面卡頓），這時也要算按了一下。</summary>
        private static bool IsDown(ButtonControl button)
        {
            // 每次都要讀 wasPressedThisFrame，Input System 才會持續追蹤
            bool pressedNow = button.wasPressedThisFrame;
            return button.isPressed || pressedNow;
        }
    }
}
