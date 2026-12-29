using System;

namespace CoverShooter.Core
{
    /// <summary>一張強化牌此刻的樣子。</summary>
    public struct CardPose
    {
        /// <summary>牌的寬度比例，翻面時經過 0。</summary>
        public float Width;
        public bool FaceUp;
        /// <summary>燒掉多少，0 完好、1 燒光。</summary>
        public float Burn;
        /// <summary>被選中時放大多少，0 到 1。</summary>
        public float Lift;
    }

    /// <summary>
    /// 選強化的演出：三張牌蓋著發下來，依序翻開讓玩家看清楚再選；
    /// 選中的那張轉一圈亮出來，其他兩張燒掉。只管時間軸，不碰規則。
    /// </summary>
    public class CardShow
    {
        public const int Count = 3;
        public const float FlipSeconds = 0.3f;
        public const float DealGap = 0.12f;
        public const float RevealSeconds = FlipSeconds + DealGap * (Count - 1);
        public const float PickSeconds = 0.8f;
        private const float BurnSeconds = 0.6f;

        private float time;
        private float pickTime;

        public CardShow()
        {
            Begin();
        }

        /// <summary>選了哪一張，還沒選是 -1。</summary>
        public int Picked { get; private set; }

        /// <summary>全部翻開之後才能選，不然就變成盲選了。</summary>
        public bool CanPick => Picked < 0 && time >= RevealSeconds - 1e-4f;

        public bool IsDone => Picked >= 0 && pickTime >= PickSeconds - 1e-4f;

        public void Begin()
        {
            time = 0f;
            pickTime = 0f;
            Picked = -1;
        }

        public void Update(float dt)
        {
            if (Picked >= 0)
                pickTime += dt;
            else
                time += dt;
        }

        public bool Pick(int index)
        {
            if (!CanPick || index < 0 || index >= Count)
                return false;
            Picked = index;
            pickTime = 0f;
            return true;
        }

        public CardPose Pose(int index)
        {
            if (Picked < 0)
                return Turning(Clamp01((time - index * DealGap) / FlipSeconds), false);

            float t = Clamp01(pickTime / PickSeconds);
            if (index != Picked)
                return new CardPose { Width = 1f, FaceUp = true, Burn = Clamp01(pickTime / BurnSeconds) };

            // 轉一整圈：正面 → 牌背 → 正面
            float turn = Ease(Clamp01(t / 0.7f));
            CardPose pose = turn < 0.5f ? Turning(turn * 2f, true) : Turning((turn - 0.5f) * 2f, false);
            pose.Lift = Ease(t);
            return pose;
        }

        /// <summary>翻半圈：前半段看到的是原來那一面，轉到側面後換另一面。</summary>
        private static CardPose Turning(float t, bool startsFaceUp) => new CardPose
        {
            Width = Math.Abs((float)Math.Cos(t * Math.PI)),
            FaceUp = t >= 0.5f ? !startsFaceUp : startsFaceUp,
        };

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));

        private static float Ease(float t) => t * t * (3f - 2f * t);
    }
}
