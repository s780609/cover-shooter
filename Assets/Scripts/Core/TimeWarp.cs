using System;

namespace CoverShooter.Core
{
    /// <summary>
    /// 打斷 Boss 時的停頓與慢動作，以及每一波最後一擊的慢動作。
    /// 只縮放時間，不碰規則。
    /// </summary>
    public class TimeWarp
    {
        private readonly EffectsBalance balance;
        private float freezeLeft;
        private float slowLeft;
        private float slowScale = 1f;

        public TimeWarp(EffectsBalance b)
        {
            balance = b;
        }

        /// <summary>一波的最後一擊正在慢動作播放；這段時間畫面也跟著慢，選強化的畫面晚一點才出來。</summary>
        public bool IsFinishing { get; private set; }

        public void Trigger()
        {
            freezeLeft = balance.hitStopSeconds;
            slowLeft = balance.slowMotionSeconds;
            slowScale = balance.slowMotionScale;
            IsFinishing = false;
        }

        public void TriggerFinisher()
        {
            freezeLeft = 0f;
            slowLeft = balance.finisherSeconds;
            slowScale = balance.finisherScale;
            IsFinishing = slowLeft > 0f;
        }

        public void Reset()
        {
            freezeLeft = 0f;
            slowLeft = 0f;
            IsFinishing = false;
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
            if (slowLeft <= 1e-5f)
                IsFinishing = false;

            return dt + slowed * slowScale;
        }
    }
}
