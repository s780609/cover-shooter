using System;

namespace CoverShooter.Core
{
    /// <summary>兩節手臂的姿勢。角度 0 是朝下，逆時針為正。</summary>
    public struct ArmPose
    {
        public float ElbowX, ElbowY, HandX, HandY;
        public float UpperArmAngle, ForearmAngle;
    }

    public static class Arm
    {
        /// <summary>從肩膀伸到目標：手肘固定往同一側彎（otherWay 換另一側），目標太遠就伸直。</summary>
        public static ArmPose Solve(float shoulderX, float shoulderY, float upper, float fore, float targetX, float targetY, bool otherWay = false)
        {
            float dx = targetX - shoulderX, dy = targetY - shoulderY;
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
            if (otherWay)
                side = -side;
            var pose = new ArmPose
            {
                ElbowX = shoulderX + dx * along + dy * side,
                ElbowY = shoulderY + dy * along - dx * side,
                HandX = shoulderX + dx * reach,
                HandY = shoulderY + dy * reach,
            };
            pose.UpperArmAngle = DownAngle(pose.ElbowX - shoulderX, pose.ElbowY - shoulderY);
            pose.ForearmAngle = DownAngle(pose.HandX - pose.ElbowX, pose.HandY - pose.ElbowY);
            return pose;
        }

        private static float DownAngle(float dx, float dy) => (float)(Math.Atan2(dx, -dy) * 180.0 / Math.PI);
    }
}
