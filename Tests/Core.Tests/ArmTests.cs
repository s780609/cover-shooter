using System;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class ArmTests
    {
        private static float Distance(float ax, float ay, float bx, float by) =>
            (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        [Test]
        public void ReachableTarget_HandLandsOnIt_AndBothBonesKeepTheirLength()
        {
            ArmPose arm = Arm.Solve(1f, 2f, 0.4f, 0.42f, 1.5f, 2.3f);

            Assert.That(arm.HandX, Is.EqualTo(1.5f).Within(1e-3f));
            Assert.That(arm.HandY, Is.EqualTo(2.3f).Within(1e-3f));
            Assert.That(Distance(1f, 2f, arm.ElbowX, arm.ElbowY), Is.EqualTo(0.4f).Within(1e-3f));
            Assert.That(Distance(arm.ElbowX, arm.ElbowY, arm.HandX, arm.HandY), Is.EqualTo(0.42f).Within(1e-3f));
        }

        [Test]
        public void TargetTooFar_ArmStretchesTowardIt()
        {
            ArmPose arm = Arm.Solve(0f, 0f, 0.4f, 0.42f, 5f, 0f);

            Assert.That(arm.HandX, Is.EqualTo(0.82f).Within(0.01f));
            Assert.That(arm.HandY, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void Angles_AreMeasuredFromStraightDown()
        {
            // 手在肩膀正下方、剛好伸直：兩節都朝下，角度是 0
            ArmPose down = Arm.Solve(0f, 0f, 0.4f, 0.42f, 0f, -0.82f);
            Assert.That(down.UpperArmAngle, Is.EqualTo(0f).Within(3f));
            Assert.That(down.ForearmAngle, Is.EqualTo(0f).Within(3f));

            // 手在肩膀正右方：逆時針轉 90 度
            ArmPose right = Arm.Solve(0f, 0f, 0.4f, 0.42f, 0.82f, 0f);
            Assert.That(right.ForearmAngle, Is.EqualTo(90f).Within(3f));
        }

        [Test]
        public void OtherWay_BendsTheElbowToTheOppositeSide_AndStillReaches()
        {
            ArmPose normal = Arm.Solve(0f, 0f, 0.4f, 0.5f, 0.1f, -0.5f), other = Arm.Solve(0f, 0f, 0.4f, 0.5f, 0.1f, -0.5f, true);

            Assert.That(normal.ElbowX, Is.LessThan(0f));
            Assert.That(other.ElbowX, Is.GreaterThan(0.1f));
            Assert.That(other.HandX, Is.EqualTo(0.1f).Within(1e-4f));
            Assert.That(other.HandY, Is.EqualTo(-0.5f).Within(1e-4f));
        }
    }
}
