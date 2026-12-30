using System;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class FireMotionTests
    {
        private const float ShotInterval = 0.125f;

        private static FireMotion After(int shots, float interval = ShotInterval)
        {
            var motion = new FireMotion();
            for (int i = 0; i < shots; i++)
            {
                if (i > 0)
                    motion.Update(interval);
                motion.Fire();
            }
            return motion;
        }

        [Test]
        public void AtRest_NothingMoves()
        {
            var motion = new FireMotion();
            motion.Update(1f);

            Assert.That(motion.Back, Is.EqualTo(0f));
            Assert.That(motion.Rise, Is.EqualTo(0f));
            Assert.That(motion.Twist, Is.EqualTo(0f));
            Assert.That(motion.BodyPush, Is.EqualTo(0f));
            Assert.That(motion.FlashVisible, Is.False);
        }

        [Test]
        public void Fire_KicksTheGunBackAndPushesTheBody_ThenBothReturn()
        {
            FireMotion motion = After(1);
            Assert.That(motion.Back, Is.GreaterThan(0.1f));
            Assert.That(motion.BodyPush, Is.GreaterThan(0.02f));

            motion.Update(0.05f);
            Assert.That(motion.Back, Is.InRange(0.001f, 0.1f), "後座力要慢慢回來，不是一格就沒了");

            motion.Update(0.6f);
            Assert.That(motion.Back, Is.EqualTo(0f));
            Assert.That(motion.BodyPush, Is.EqualTo(0f));
        }

        [Test]
        public void Fire_ThrowsTheUpperBodyBack_AndItRecoversBeforeTheNextShot()
        {
            FireMotion motion = After(1);
            Assert.That(motion.Lean, Is.LessThan(-4f), "要一眼看得出身體被頂了一下");
            Assert.That(motion.Squash, Is.LessThan(0.97f));
            Assert.That(motion.Recoiling, Is.True);

            motion.Update(0.1f);
            Assert.That(motion.Recoiling, Is.False, "下一發之前要回到瞄準的圖，連射才會一頓一頓");
            Assert.That(motion.Squash, Is.EqualTo(1f));

            motion.Update(1f);
            Assert.That(motion.Lean, Is.EqualTo(0f));
        }

        [Test]
        public void Flash_ShowsOnlyForAMoment()
        {
            FireMotion motion = After(1);
            Assert.That(motion.FlashVisible, Is.True);

            motion.Update(0.07f);
            Assert.That(motion.FlashVisible, Is.False, "火光比兩發子彈的間隔短，連射時才會一閃一閃");
        }

        [Test]
        public void SustainedFire_LiftsTheMuzzleMoreThanOneShot_ButOnlySoFar()
        {
            float single = After(1).Rise, burst = After(8).Rise, endless = After(200).Rise;

            Assert.That(single, Is.GreaterThan(0f));
            Assert.That(burst, Is.GreaterThan(single * 2f));
            Assert.That(endless, Is.LessThanOrEqualTo(FireMotion.MaxRise + 1e-4f));
            Assert.That(endless, Is.EqualTo(After(400).Rise).Within(1e-3f), "一直射不會越抬越高");
        }

        [Test]
        public void AfterFiringStops_TheGunSettles()
        {
            FireMotion motion = After(30);
            motion.Update(1f);

            Assert.That(motion.Rise, Is.EqualTo(0f));
            Assert.That(motion.Twist, Is.EqualTo(0f));
        }

        [Test]
        public void EachShot_TwistsTheGunToTheOtherSide_AndFlipsTheFlash()
        {
            FireMotion first = After(1), second = After(2);

            Assert.That(Math.Abs(first.Twist), Is.GreaterThan(0.5f));
            Assert.That(Math.Sign(first.Twist), Is.EqualTo(-Math.Sign(second.Twist)));
            Assert.That(first.FlashFlipped, Is.Not.EqualTo(second.FlashFlipped));
        }

        [Test]
        public void Flash_ChangesSizeFromShotToShot_WithinReason()
        {
            float smallest = float.MaxValue, largest = 0f;
            for (int shots = 1; shots <= 12; shots++)
            {
                float scale = After(shots).FlashScale;
                smallest = Math.Min(smallest, scale);
                largest = Math.Max(largest, scale);
            }

            Assert.That(smallest, Is.GreaterThanOrEqualTo(0.75f));
            Assert.That(largest, Is.LessThanOrEqualTo(1.25f));
            Assert.That(largest - smallest, Is.GreaterThan(0.15f));
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            FireMotion motion = After(10);
            motion.Reset();

            Assert.That(motion.Back, Is.EqualTo(0f));
            Assert.That(motion.Rise, Is.EqualTo(0f));
            Assert.That(motion.FlashVisible, Is.False);
        }
    }
}
