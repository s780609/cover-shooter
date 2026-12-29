using System;

namespace CoverShooter.Core
{
    /// <summary>打斷 Boss 時的停頓與慢動作。只縮放傳給 GameSession 的時間。</summary>
    public class TimeWarp
    {
        private readonly EffectsBalance balance;
        private float freezeLeft;
        private float slowLeft;

        public TimeWarp(EffectsBalance b)
        {
            balance = b;
        }

        public void Trigger()
        {
            freezeLeft = balance.hitStopSeconds;
            slowLeft = balance.slowMotionSeconds;
        }

        public void Reset()
        {
            freezeLeft = 0f;
            slowLeft = 0f;
        }

        /// <summary>輸入真實經過的秒數，回傳遊戲該推進的秒數。</summary>
        public float Apply(float dt)
        {
            float frozen = Math.Min(dt, freezeLeft);
            freezeLeft -= frozen;
            dt -= frozen;

            float slowed = Math.Min(dt, slowLeft);
            slowLeft -= slowed;
            dt -= slowed;

            return dt + slowed * balance.slowMotionScale;
        }
    }
}
