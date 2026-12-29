using System;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class ReloadMotionTests
    {
        private const float Step = 0.004f;

        private static CharacterRig Rig() => new CharacterRig
        {
            restGrip = new Point2 { x = 0.27f, y = -0.13f },
            restGunAngle = -30f,
            reloadGunAngle = -56f,
            shoulder = new Point2 { x = 0.02f, y = 0.04f },
            upperArmLength = 0.4f,
            forearmLength = 0.42f,
            pouch = new Point2 { x = -0.2f, y = -0.46f },
            groundY = -1.25f,
            magazineWell = new Point2 { x = 0.2f, y = 0.12f },
            supportHand = new Point2 { x = 0.02f, y = 0.36f },
        };

        private static float Distance(float x1, float y1, float x2, float y2) =>
            (float)Math.Sqrt((x1 - x2) * (x1 - x2) + (y1 - y2) * (y1 - y2));

        /// <summary>槍上的一點在角色座標的位置。</summary>
        private static (float x, float y) OnGun(ReloadPose pose, Point2 local)
        {
            double a = pose.GunAngle * Math.PI / 180.0;
            return ((float)(pose.GunX + local.x * Math.Cos(a) - local.y * Math.Sin(a)),
                (float)(pose.GunY + local.x * Math.Sin(a) + local.y * Math.Cos(a)));
        }

        [Test]
        public void StartAndEnd_AreTheSameRestPose()
        {
            CharacterRig rig = Rig();
            ReloadPose start = ReloadMotion.At(rig, 0f), end = ReloadMotion.At(rig, 1f);

            Assert.That(start.GunAngle, Is.EqualTo(rig.restGunAngle).Within(0.01f));
            Assert.That(end.GunAngle, Is.EqualTo(start.GunAngle).Within(0.01f));
            Assert.That(Distance(start.HandX, start.HandY, end.HandX, end.HandY), Is.LessThan(0.001f));
            Assert.That(start.MagazineVisible && end.MagazineVisible, Is.True);
            Assert.That(start.DropAlpha, Is.EqualTo(0f));
            Assert.That(end.DropAlpha, Is.EqualTo(0f));
        }

        [Test]
        public void Gun_StaysInTheOtherHand_AndTiltsForTheReload()
        {
            CharacterRig rig = Rig();
            for (float p = 0f; p <= 1f; p += Step)
            {
                ReloadPose pose = ReloadMotion.At(rig, p);
                Assert.That(Distance(pose.GunX, pose.GunY, rig.restGrip.x, rig.restGrip.y), Is.LessThan(0.001f), $"p={p}");
            }
            Assert.That(ReloadMotion.At(rig, 0.4f).GunAngle, Is.EqualTo(rig.reloadGunAngle).Within(0.01f));
        }

        [Test]
        public void MagazineInTheGun_SitsInTheWell()
        {
            CharacterRig rig = Rig();
            foreach (float p in new[] { 0f, 0.05f, 0.1f, 0.86f, 0.95f, 1f })
            {
                ReloadPose pose = ReloadMotion.At(rig, p);
                (float x, float y) = OnGun(pose, rig.magazineWell);
                Assert.That(pose.MagazineVisible, Is.True, $"p={p}");
                Assert.That(Distance(pose.MagazineX, pose.MagazineY, x, y), Is.LessThan(0.001f), $"p={p}");
            }
        }

        [Test]
        public void Hand_NeverJumps()
        {
            CharacterRig rig = Rig();
            ReloadPose last = ReloadMotion.At(rig, 0f);
            for (float p = Step; p <= 1f; p += Step)
            {
                ReloadPose pose = ReloadMotion.At(rig, p);
                Assert.That(Distance(pose.HandX, pose.HandY, last.HandX, last.HandY), Is.LessThan(0.05f), $"手在 p={p} 瞬間移動");
                Assert.That(Distance(pose.ElbowX, pose.ElbowY, last.ElbowX, last.ElbowY), Is.LessThan(0.05f), $"手肘在 p={p} 瞬間移動");
                last = pose;
            }
        }

        [Test]
        public void Magazine_OnlyMovesWithTheHandOrTheGun()
        {
            CharacterRig rig = Rig();
            ReloadPose last = ReloadMotion.At(rig, 0f);
            bool wasHidden = false;
            for (float p = Step; p <= 1f; p += Step)
            {
                ReloadPose pose = ReloadMotion.At(rig, p);
                if (pose.MagazineVisible && last.MagazineVisible)
                    Assert.That(Distance(pose.MagazineX, pose.MagazineY, last.MagazineX, last.MagazineY), Is.LessThan(0.05f), $"彈匣在 p={p} 瞬間移動");
                if (pose.MagazineVisible)
                    Assert.That(Distance(pose.MagazineX, pose.MagazineY, pose.HandX, pose.HandY) < 0.2f
                        || Distance(pose.MagazineX, pose.MagazineY, OnGun(pose, rig.magazineWell).x, OnGun(pose, rig.magazineWell).y) < 0.001f,
                        Is.True, $"彈匣在 p={p} 沒人拿");
                wasHidden |= !pose.MagazineVisible;
                last = pose;
            }
            Assert.That(wasHidden, Is.True, "舊彈匣丟掉後、拿出新彈匣前，手上應該是空的");
        }

        [Test]
        public void OldMagazine_DropsFromTheHand_ToTheGround_ThenDisappears()
        {
            CharacterRig rig = Rig();
            ReloadPose last = ReloadMotion.At(rig, 0f);
            bool dropped = false;
            for (float p = Step; p <= 1f; p += Step)
            {
                ReloadPose pose = ReloadMotion.At(rig, p);
                if (pose.DropAlpha > 0f)
                {
                    if (!dropped)
                        Assert.That(Distance(pose.DropX, pose.DropY, last.MagazineX, last.MagazineY), Is.LessThan(0.06f), "要從手上的位置開始掉");
                    else
                        Assert.That(pose.DropY, Is.LessThanOrEqualTo(last.DropY + 0.0001f), $"p={p}");
                    Assert.That(pose.DropY, Is.GreaterThanOrEqualTo(rig.groundY), $"p={p}");
                    dropped = true;
                }
                last = pose;
            }
            Assert.That(dropped, Is.True);
            Assert.That(ReloadMotion.At(rig, 0.8f).DropAlpha, Is.EqualTo(0f));
        }

        [Test]
        public void Arm_KeepsItsLength_AndReachesTheHand()
        {
            CharacterRig rig = Rig();
            for (float p = 0f; p <= 1f; p += Step)
            {
                ReloadPose pose = ReloadMotion.At(rig, p);
                Assert.That(Distance(rig.shoulder.x, rig.shoulder.y, pose.ElbowX, pose.ElbowY), Is.EqualTo(rig.upperArmLength).Within(0.001f), $"p={p}");
                Assert.That(Distance(pose.ElbowX, pose.ElbowY, pose.HandX, pose.HandY), Is.EqualTo(rig.forearmLength).Within(0.001f), $"p={p}");
            }
        }

        [Test]
        public void ArmAngles_PointFromShoulderToElbowToHand()
        {
            CharacterRig rig = Rig();
            ReloadPose pose = ReloadMotion.At(rig, 0.5f);
            double upper = pose.UpperArmAngle * Math.PI / 180.0, fore = pose.ForearmAngle * Math.PI / 180.0;

            // 0 度朝下，逆時針為正
            Assert.That(rig.shoulder.x + rig.upperArmLength * Math.Sin(upper), Is.EqualTo(pose.ElbowX).Within(0.001));
            Assert.That(rig.shoulder.y - rig.upperArmLength * Math.Cos(upper), Is.EqualTo(pose.ElbowY).Within(0.001));
            Assert.That(pose.ElbowX + rig.forearmLength * Math.Sin(fore), Is.EqualTo(pose.HandX).Within(0.001));
            Assert.That(pose.ElbowY - rig.forearmLength * Math.Cos(fore), Is.EqualTo(pose.HandY).Within(0.001));
        }

        [Test]
        public void TargetOutOfReach_StretchesTheArmInsteadOfBreaking()
        {
            CharacterRig rig = Rig();
            rig.pouch = new Point2 { x = -3f, y = -3f };
            for (float p = 0f; p <= 1f; p += Step)
            {
                ReloadPose pose = ReloadMotion.At(rig, p);
                Assert.That(float.IsNaN(pose.HandX) || float.IsNaN(pose.ElbowX) || float.IsNaN(pose.UpperArmAngle), Is.False, $"p={p}");
                Assert.That(Distance(pose.ElbowX, pose.ElbowY, pose.HandX, pose.HandY), Is.EqualTo(rig.forearmLength).Within(0.001f), $"p={p}");
            }
        }

        [Test]
        public void NewMagazine_SpinsOneFullTurnInTheHand_OnTheWayToTheGun()
        {
            var rig = new CharacterRig();
            // 從腰後拿出來（0.54）到對準槍（0.74）之間
            float turned = 0f, previous = ReloadMotion.At(rig, 0.54f).MagazineAngle;
            for (int i = 1; i <= 100; i++)
            {
                float angle = ReloadMotion.At(rig, 0.54f + 0.2f * i / 100f).MagazineAngle;
                // 轉滿一圈後角度可以回到 0 度那一側，畫面上是同一個方向
                float step = angle - previous;
                step -= 360f * (float)Math.Round(step / 360f);
                Assert.That(Math.Abs(step), Is.LessThan(20f), "轉動要連續");
                turned += step;
                previous = angle;
            }

            Assert.That(Math.Abs(turned), Is.EqualTo(360f).Within(1f));
            ReloadPose presented = ReloadMotion.At(rig, 0.74f);
            Assert.That(presented.MagazineAngle, Is.EqualTo(presented.GunAngle + 90f).Within(0.5f), "轉完要剛好對準彈匣口");
        }
    }
}
