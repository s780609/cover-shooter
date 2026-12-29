using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class AimCursorTests
    {
        private AimCursor cursor;

        [SetUp]
        public void SetUp() => cursor = new AimCursor();

        private void Drag(bool touching, bool startedNew, float x, float y, float speed = 1f) =>
            cursor.Drag(touching, startedNew, x, y, speed, 8f, 4.5f);

        [Test]
        public void StartsInTheMiddle()
        {
            Assert.That(cursor.X, Is.EqualTo(0f));
            Assert.That(cursor.Y, Is.EqualTo(0f));
        }

        [Test]
        public void TouchingDown_DoesNotMoveTheCrosshair()
        {
            Drag(true, true, 5f, -3f);

            Assert.That(cursor.X, Is.EqualTo(0f));
            Assert.That(cursor.Y, Is.EqualTo(0f));
        }

        [Test]
        public void Dragging_MovesTheCrosshairByTheSameAmount_TimesTheSpeed()
        {
            Drag(true, true, 5f, -3f, 2f);
            Drag(true, false, 5.5f, -2f, 2f);

            Assert.That(cursor.X, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(cursor.Y, Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void LiftingAndTouchingSomewhereElse_DoesNotJump()
        {
            Drag(true, true, 0f, 0f);
            Drag(true, false, 1f, 1f);
            Drag(false, false, 1f, 1f);
            Drag(true, true, -6f, -4f);
            Drag(true, false, -5f, -4f);

            Assert.That(cursor.X, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(cursor.Y, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void AnotherFingerTakingOver_DoesNotJump()
        {
            Drag(true, true, 0f, 0f);
            Drag(true, false, 1f, 0f);
            // 第二根手指按在別的地方，從它開始算
            Drag(true, true, 6f, 3f);
            Drag(true, false, 6f, 4f);

            Assert.That(cursor.X, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(cursor.Y, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void StaysInsideTheField()
        {
            Drag(true, true, 0f, 0f);
            Drag(true, false, 100f, -100f);

            Assert.That(cursor.X, Is.EqualTo(8f));
            Assert.That(cursor.Y, Is.EqualTo(-4.5f));

            // 撞到邊緣後往回拖要馬上有反應，不用先把超出去的距離拖回來
            Drag(true, false, 99f, -99f);
            Assert.That(cursor.X, Is.EqualTo(7f).Within(1e-4f));
            Assert.That(cursor.Y, Is.EqualTo(-3.5f).Within(1e-4f));
        }

        [Test]
        public void MoveTo_PutsTheCrosshairThere_AndCenterBringsItBack()
        {
            cursor.MoveTo(3f, -2f, 8f, 4.5f);
            Assert.That(cursor.X, Is.EqualTo(3f));
            Assert.That(cursor.Y, Is.EqualTo(-2f));

            cursor.MoveTo(30f, 0f, 8f, 4.5f);
            Assert.That(cursor.X, Is.EqualTo(8f));

            cursor.Center();
            Assert.That(cursor.X, Is.EqualTo(0f));
            Assert.That(cursor.Y, Is.EqualTo(0f));
        }
    }
}
