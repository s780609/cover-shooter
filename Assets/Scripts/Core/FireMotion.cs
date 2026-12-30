using System;

namespace CoverShooter.Core
{
    /// <summary>
    /// 射擊時槍和身體怎麼動：每一發往後頂一下再彈回來，連射時槍口慢慢抬高、左右晃，停火後歸位。
    /// 只算數字，畫面由 PlayerView 套用；換角色不用改這裡。
    /// </summary>
    public sealed class FireMotion
    {
        /// <summary>連射時槍最多抬高多少（遊戲單位）。</summary>
        public const float MaxRise = 0.1f;

        private const float KickDecay = 11f;
        private const float HeatPerShot = 0.2f;
        private const float HeatDecay = 1.2f;
        private const float FlashSeconds = 0.045f;

        private float kick, heat, sinceShot = float.MaxValue;
        private int shots;

        /// <summary>槍沿著槍管往後退多少。</summary>
        public float Back => 0.2f * kick;

        /// <summary>槍在畫面上抬高多少。</summary>
        public float Rise => MaxRise * heat;

        /// <summary>槍歪掉的角度，每一發換一邊。</summary>
        public float Twist => kick <= 0f ? 0f : (shots % 2 == 0 ? -1f : 1f) * (1.2f + 2.3f * heat) * kick;

        /// <summary>身體被後座力往下壓多少。</summary>
        public float BodyPush => 0.07f * kick + 0.03f * heat;

        /// <summary>上半身被槍托頂得往持槍那一側轉幾度（逆時針為正，所以是負的）。</summary>
        public float Lean => -(4.5f * kick + 2f * heat);

        /// <summary>上半身被壓扁的比例；1 是沒有變形。</summary>
        public float Squash => 1f - 0.045f * kick;

        /// <summary>這一刻該不該換成 fire 圖：比火光久一點，比兩發的間隔短。</summary>
        public bool Recoiling => kick > 0.3f;

        public bool FlashVisible => sinceShot < FlashSeconds;

        /// <summary>每一發的火光大小不一樣。</summary>
        public float FlashScale => 0.8f + 0.4f * (shots * 7 % 10) / 9f;

        public bool FlashFlipped => shots % 2 == 0;

        public void Fire()
        {
            kick = 1f;
            heat = Math.Min(1f, heat + HeatPerShot);
            sinceShot = 0f;
            shots++;
        }

        public void Update(float dt)
        {
            kick = Math.Max(0f, kick - dt * KickDecay);
            heat = Math.Max(0f, heat - dt * HeatDecay);
            if (sinceShot < float.MaxValue)
                sinceShot += dt;
        }

        public void Reset()
        {
            kick = 0f;
            heat = 0f;
            sinceShot = float.MaxValue;
            shots = 0;
        }
    }
}
