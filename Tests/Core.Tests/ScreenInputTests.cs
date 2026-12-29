using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class PointerGateTests
    {
        private PointerGate gate;

        [SetUp]
        public void SetUp() => gate = new PointerGate();

        [Test]
        public void HoldingInside_IsHeld()
        {
            Assert.That(gate.Update(false, true), Is.False);
            Assert.That(gate.Update(true, true), Is.True);
            Assert.That(gate.Update(false, true), Is.False);
        }

        [Test]
        public void LeavingTheWindow_ReleasesUntilPressedAgain()
        {
            gate.Update(true, true);

            Assert.That(gate.Update(true, false), Is.False);
            Assert.That(gate.Update(true, true), Is.False, "滑回來也不能自動探頭");
            gate.Update(false, true);
            Assert.That(gate.Update(true, true), Is.True);
        }

        [Test]
        public void LosingFocus_ReleasesUntilPressedAgain()
        {
            gate.Update(true, true);

            gate.Lose();

            Assert.That(gate.Update(true, true), Is.False);
            gate.Update(false, true);
            Assert.That(gate.Update(true, true), Is.True);
        }
    }

    public class PressTrackerTests
    {
        private PressTracker tracker;

        /// <summary>從「畫面剛出現、手指已放開」開始。</summary>
        [SetUp]
        public void SetUp()
        {
            tracker = new PressTracker();
            tracker.Update(false, -1);
        }

        [Test]
        public void PressAndReleaseOnSameButton_Clicks()
        {
            Assert.That(tracker.Update(true, 1), Is.EqualTo(-1));
            Assert.That(tracker.PressedOn, Is.EqualTo(1));
            Assert.That(tracker.Update(false, 1), Is.EqualTo(1));
            Assert.That(tracker.Update(false, 1), Is.EqualTo(-1), "只觸發一次");
        }

        [Test]
        public void ReleaseElsewhere_DoesNotClick()
        {
            tracker.Update(true, 1);
            Assert.That(tracker.Update(false, 2), Is.EqualTo(-1));

            tracker.Update(true, -1);
            Assert.That(tracker.Update(false, 1), Is.EqualTo(-1), "從外面滑進來不算");
        }

        [Test]
        public void HeldSinceBeforeScreenAppeared_DoesNotClick()
        {
            tracker.Update(true, -1);

            tracker.Reset();

            Assert.That(tracker.Update(true, 1), Is.EqualTo(-1));
            Assert.That(tracker.Update(false, 1), Is.EqualTo(-1));
            tracker.Update(true, 1);
            Assert.That(tracker.Update(false, 1), Is.EqualTo(1));
        }
    }

    public class ScreenLayoutTests
    {
        private static ScreenLayout Layout(float width, float height)
        {
            var layout = new ScreenLayout();
            layout.Resize(width, height);
            return layout;
        }

        private static void AssertView(ScreenLayout layout, float x, float y, float width, float height)
        {
            Assert.That(layout.ViewX, Is.EqualTo(x).Within(1e-3f));
            Assert.That(layout.ViewY, Is.EqualTo(y).Within(1e-3f));
            Assert.That(layout.ViewWidth, Is.EqualTo(width).Within(1e-3f));
            Assert.That(layout.ViewHeight, Is.EqualTo(height).Within(1e-3f));
        }

        [Test]
        public void View_StaysSixteenByNine()
        {
            AssertView(Layout(1600f, 900f), 0f, 0f, 1f, 1f);
            // 比較寬：左右留黑
            AssertView(Layout(2000f, 900f), 0.1f, 0f, 0.8f, 1f);
            // 比較高：上下留黑
            AssertView(Layout(1600f, 1200f), 0f, 0.125f, 1f, 0.75f);
        }

        [Test]
        public void Pixels_MapToGameUnits()
        {
            ScreenLayout layout = Layout(2000f, 900f);

            Assert.That(layout.ToGameX(200f), Is.EqualTo(-8f).Within(1e-3f));
            Assert.That(layout.ToGameX(1000f), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(layout.ToGameX(1800f), Is.EqualTo(8f).Within(1e-3f));
            Assert.That(layout.ToGameY(0f), Is.EqualTo(-4.5f).Within(1e-3f));
            Assert.That(layout.ToGameY(900f), Is.EqualTo(4.5f).Within(1e-3f));
        }

        [Test]
        public void PointsInBlackBars_ClampToEdge()
        {
            ScreenLayout layout = Layout(2000f, 900f);

            Assert.That(layout.Contains(10f, 450f), Is.True, "黑邊還在視窗裡");
            Assert.That(layout.ToGameX(10f), Is.EqualTo(-8f));
            Assert.That(layout.Contains(-1f, 450f), Is.False);
            Assert.That(layout.Contains(10f, 901f), Is.False);
        }

        [Test]
        public void Portrait_OnlyWhenTallerThanWide()
        {
            Assert.That(Layout(390f, 844f).IsPortrait, Is.True);
            Assert.That(Layout(844f, 390f).IsPortrait, Is.False);
            Assert.That(Layout(800f, 800f).IsPortrait, Is.False);
        }
    }

    public class TimeWarpTests
    {
        private static TimeWarp Create() => new TimeWarp(new EffectsBalance { hitStopSeconds = 0.1f, slowMotionSeconds = 0.4f, slowMotionScale = 0.25f });

        [Test]
        public void WithoutTrigger_TimeIsUnchanged()
        {
            Assert.That(Create().Apply(0.02f), Is.EqualTo(0.02f));
        }

        [Test]
        public void Trigger_FreezesThenSlowsThenRecovers()
        {
            TimeWarp warp = Create();
            warp.Trigger();

            Assert.That(warp.Apply(0.05f), Is.EqualTo(0f));
            // 還剩 0.05 秒停頓，其餘 0.05 秒是慢動作
            Assert.That(warp.Apply(0.1f), Is.EqualTo(0.0125f).Within(1e-5f));
            Assert.That(warp.Apply(0.3f), Is.EqualTo(0.075f).Within(1e-5f));
            // 還剩 0.05 秒慢動作，其餘恢復正常
            Assert.That(warp.Apply(0.1f), Is.EqualTo(0.0625f).Within(1e-5f));
            Assert.That(warp.Apply(0.1f), Is.EqualTo(0.1f));
        }

        [Test]
        public void Reset_CancelsWarp()
        {
            TimeWarp warp = Create();
            warp.Trigger();

            warp.Reset();

            Assert.That(warp.Apply(0.02f), Is.EqualTo(0.02f));
        }
    }
}
