using System;

namespace CoverShooter.Core
{
    /// <summary>換彈動作某一瞬間各部位的位置。角度 0 是朝下（手臂）或朝上（槍、彈匣），逆時針為正。</summary>
    public struct ReloadPose
    {
        public float GunX, GunY, GunAngle;
        public float ElbowX, ElbowY, HandX, HandY;
        public float UpperArmAngle, ForearmAngle;
        public bool MagazineVisible;
        public float MagazineX, MagazineY, MagazineAngle;
        /// <summary>丟掉的舊彈匣；DropAlpha 是 0 就不用畫。</summary>
        public float DropX, DropY, DropAngle, DropAlpha;
    }

    /// <summary>
    /// 換彈動作：槍傾斜 → 手抽出舊彈匣丟掉 → 伸到腰後拿新的 → 裝上拍緊 → 槍擺正。
    /// 只用 CharacterRig 的關節位置算，換角色不用改這裡。
    /// </summary>
    public static class ReloadMotion
    {
        // 各階段在整個換彈時間裡的結束點
        private const float Reach = 0.12f;
        private const float Pull = 0.26f;
        private const float ToPouch = 0.48f;
        private const float Grab = 0.54f;
        private const float Present = 0.74f;
        private const float Seat = 0.82f;
        private const float Settle = 0.9f;

        private const float PullDistance = 0.16f;
        /// <summary>手握在彈匣中心往外多遠。</summary>
        private const float HoldOffset = 0.08f;
        private const float SlapDegrees = 5f;
        private const float FallSeconds = 0.4f;
        private const float Gravity = 14f;

        public static ReloadPose At(CharacterRig rig, float progress)
        {
            float p = Clamp01(progress);
            var pose = new ReloadPose { GunX = rig.restGrip.x, GunY = rig.restGrip.y };

            float tilt = rig.reloadGunAngle;
            if (p < Reach)
                pose.GunAngle = Lerp(rig.restGunAngle, tilt, Ease(p / Reach));
            else if (p < Seat)
                pose.GunAngle = tilt;
            else if (p < Settle)
                pose.GunAngle = tilt + SlapDegrees * (float)Math.Sin(Math.PI * (p - Seat) / (Settle - Seat));
            else
                pose.GunAngle = Lerp(tilt, rig.restGunAngle, Ease((p - Settle) / (1f - Settle)));

            // 彈匣從槍的這一側抽出來
            Rotate(1f, 0f, pose.GunAngle, out float outX, out float outY);
            OnGun(rig, pose.GunAngle, rig.magazineWell, out float wellX, out float wellY);
            OnGun(rig, pose.GunAngle, rig.supportHand, out float restX, out float restY);
            float pulledX = wellX + outX * PullDistance, pulledY = wellY + outY * PullDistance;
            float holdX = outX * HoldOffset, holdY = outY * HoldOffset;

            float handX, handY;
            pose.MagazineVisible = true;
            pose.MagazineX = wellX;
            pose.MagazineY = wellY;
            if (p < Reach)
            {
                float t = Ease(p / Reach);
                handX = Lerp(restX, wellX + holdX, t);
                handY = Lerp(restY, wellY + holdY, t);
            }
            else if (p < Pull)
            {
                float t = Ease((p - Reach) / (Pull - Reach));
                pose.MagazineX = Lerp(wellX, pulledX, t);
                pose.MagazineY = Lerp(wellY, pulledY, t);
                handX = pose.MagazineX + holdX;
                handY = pose.MagazineY + holdY;
            }
            else if (p < ToPouch)
            {
                float t = Ease((p - Pull) / (ToPouch - Pull));
                handX = Lerp(pulledX + holdX, rig.pouch.x, t);
                handY = Lerp(pulledY + holdY, rig.pouch.y, t);
                pose.MagazineVisible = false;
            }
            else if (p < Present)
            {
                float t = p < Grab ? 0f : Ease((p - Grab) / (Present - Grab));
                handX = Lerp(rig.pouch.x, pulledX + holdX, t);
                handY = Lerp(rig.pouch.y, pulledY + holdY, t);
                pose.MagazineX = handX - holdX;
                pose.MagazineY = handY - holdY;
            }
            else if (p < Seat)
            {
                float t = Ease((p - Present) / (Seat - Present));
                pose.MagazineX = Lerp(pulledX, wellX, t);
                pose.MagazineY = Lerp(pulledY, wellY, t);
                handX = pose.MagazineX + holdX;
                handY = pose.MagazineY + holdY;
            }
            else if (p < Settle)
            {
                handX = wellX + holdX;
                handY = wellY + holdY;
            }
            else
            {
                float t = Ease((p - Settle) / (1f - Settle));
                handX = Lerp(wellX + holdX, restX, t);
                handY = Lerp(wellY + holdY, restY, t);
            }
            pose.MagazineAngle = pose.GunAngle + 90f;

            float fall = p - Pull;
            if (fall >= 0f && fall < FallSeconds)
            {
                float floor = rig.groundY + 0.08f;
                float y = pulledY - Gravity * fall * fall;
                bool landed = y <= floor;
                pose.DropX = pulledX + 0.5f * fall;
                pose.DropY = landed ? floor : y;
                pose.DropAngle = landed ? 90f : tilt + 90f - 700f * fall;
                pose.DropAlpha = 1f - Ease((fall - FallSeconds * 0.6f) / (FallSeconds * 0.4f));
            }

            SolveArm(rig, handX, handY, ref pose);
            return pose;
        }

        /// <summary>兩節手臂：手肘固定往同一側彎，目標太遠就伸直。</summary>
        private static void SolveArm(CharacterRig rig, float targetX, float targetY, ref ReloadPose pose)
        {
            float upper = rig.upperArmLength, fore = rig.forearmLength;
            float dx = targetX - rig.shoulder.x, dy = targetY - rig.shoulder.y;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            if (distance < 0.0001f)
            {
                dx = 0f;
                dy = -1f;
                distance = 1f;
            }
            dx /= distance;
            dy /= distance;
            float reach = Math.Max(Math.Abs(upper - fore) + 0.001f, Math.Min(upper + fore - 0.001f, distance));

            float along = (upper * upper - fore * fore + reach * reach) / (2f * reach);
            float side = (float)Math.Sqrt(Math.Max(0f, upper * upper - along * along));
            pose.ElbowX = rig.shoulder.x + dx * along + dy * side;
            pose.ElbowY = rig.shoulder.y + dy * along - dx * side;
            pose.HandX = rig.shoulder.x + dx * reach;
            pose.HandY = rig.shoulder.y + dy * reach;
            pose.UpperArmAngle = DownAngle(pose.ElbowX - rig.shoulder.x, pose.ElbowY - rig.shoulder.y);
            pose.ForearmAngle = DownAngle(pose.HandX - pose.ElbowX, pose.HandY - pose.ElbowY);
        }

        private static float DownAngle(float dx, float dy) => (float)(Math.Atan2(dx, -dy) * 180.0 / Math.PI);

        private static void OnGun(CharacterRig rig, float angle, Point2 local, out float x, out float y)
        {
            Rotate(local.x, local.y, angle, out x, out y);
            x += rig.restGrip.x;
            y += rig.restGrip.y;
        }

        private static void Rotate(float x, float y, float degrees, out float rx, out float ry)
        {
            double a = degrees * Math.PI / 180.0;
            rx = (float)(x * Math.Cos(a) - y * Math.Sin(a));
            ry = (float)(x * Math.Sin(a) + y * Math.Cos(a));
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        private static float Ease(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
