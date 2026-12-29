using System.Collections.Generic;

namespace CoverShooter.Core
{
    /// <summary>一根正按著螢幕的手指。</summary>
    public struct TouchPoint
    {
        public int Id;
        public float X;
        public float Y;
    }

    /// <summary>
    /// 多指時決定聽哪一根：最後按下的那根。它放開就算放開，
    /// 還留在螢幕上的舊手指不會接手，要重新按下才算。
    /// </summary>
    public class TouchPicker
    {
        private readonly HashSet<int> known = new HashSet<int>();
        private readonly HashSet<int> down = new HashSet<int>();
        private int activeId;

        public bool Pressed { get; private set; }
        /// <summary>這次更新換成一根新按下的手指。</summary>
        public bool StartedNew { get; private set; }
        /// <summary>目前手指的位置；放開後停在最後的位置。</summary>
        public float X { get; private set; }
        public float Y { get; private set; }

        /// <summary>每次更新呼叫一次，傳入所有按著的手指。</summary>
        public void Update(IReadOnlyList<TouchPoint> touches)
        {
            StartedNew = false;
            down.Clear();
            for (int i = 0; i < touches.Count; i++)
            {
                down.Add(touches[i].Id);
                if (!known.Contains(touches[i].Id))
                {
                    activeId = touches[i].Id;
                    Pressed = StartedNew = true;
                }
            }

            if (Pressed && !down.Contains(activeId))
                Pressed = false;
            for (int i = 0; Pressed && i < touches.Count; i++)
            {
                if (touches[i].Id == activeId)
                {
                    X = touches[i].X;
                    Y = touches[i].Y;
                }
            }

            known.Clear();
            known.UnionWith(down);
        }
    }
}
