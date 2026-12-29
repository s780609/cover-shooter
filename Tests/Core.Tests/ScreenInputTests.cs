using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class TouchPickerTests
    {
        private TouchPicker picker;

        [SetUp]
        public void SetUp() => picker = new TouchPicker();

        private static TouchPoint Touch(int id, float x) => new TouchPoint { Id = id, X = x, Y = x * 2f };

        [Test]
        public void OneFinger_IsFollowedUntilReleased()
        {
            picker.Update(new[] { Touch(1, 10f) });
            Assert.That(picker.Pressed && picker.StartedNew, Is.True);

            picker.Update(new[] { Touch(1, 20f) });
            Assert.That(picker.Pressed, Is.True);
            Assert.That(picker.StartedNew, Is.False);
            Assert.That(picker.X, Is.EqualTo(20f));
            Assert.That(picker.Y, Is.EqualTo(40f));

            picker.Update(new TouchPoint[0]);
            Assert.That(picker.Pressed, Is.False);
            Assert.That(picker.X, Is.EqualTo(20f), "放開後要記得位置，按鈕才知道在哪裡放開");
        }

        [Test]
        public void SecondFinger_TakesOver_AndFirstFingerNoLongerMatters()
        {
            picker.Update(new[] { Touch(1, 10f) });

            picker.Update(new[] { Touch(1, 10f), Touch(2, 50f) });
            Assert.That(picker.X, Is.EqualTo(50f));
            Assert.That(picker.StartedNew, Is.True);

            picker.Update(new[] { Touch(2, 60f) });
            Assert.That(picker.Pressed, Is.True);
            Assert.That(picker.X, Is.EqualTo(60f));
        }

        [Test]
        public void ReleasingTheActiveFinger_Releases_EvenIfAnotherStaysDown()
        {
            picker.Update(new[] { Touch(1, 10f) });
            picker.Update(new[] { Touch(1, 10f), Touch(2, 50f) });

            picker.Update(new[] { Touch(1, 10f) });
            Assert.That(picker.Pressed, Is.False, "放開就要縮回");
            picker.Update(new[] { Touch(1, 10f) });
            Assert.That(picker.Pressed, Is.False, "留在螢幕上的舊手指不能讓角色又探頭");

            picker.Update(new[] { Touch(1, 10f), Touch(3, 70f) });
            Assert.That(picker.Pressed, Is.True);
            Assert.That(picker.X, Is.EqualTo(70f));
        }
    }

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
        public void Portrait_TurnsTheFieldToNineBySixteen()
        {
            ScreenLayout phone = Layout(390f, 844f);
            Assert.That(phone.GameWidth, Is.EqualTo(9f));
            Assert.That(phone.GameHeight, Is.EqualTo(16f));

            ScreenLayout desktop = Layout(1920f, 1080f);
            Assert.That(desktop.GameWidth, Is.EqualTo(16f));
            Assert.That(desktop.GameHeight, Is.EqualTo(9f));
        }

        [Test]
        public void Portrait_ViewStaysNineBySixteen_Centered()
        {
            // 剛好 9:16 就佔滿
            AssertView(Layout(900f, 1600f), 0f, 0f, 1f, 1f);
            // 比 9:16 更長的手機：上下留黑邊
            AssertView(Layout(900f, 2000f), 0f, 0.1f, 1f, 0.8f);
            // 比 9:16 寬一點（但還是直的）：左右留黑邊
            AssertView(Layout(1000f, 1600f), 0.05f, 0f, 0.9f, 1f);
        }

        [Test]
        public void Portrait_PixelsMapToTheTallField()
        {
            ScreenLayout layout = Layout(900f, 2000f);

            Assert.That(layout.ToGameX(0f), Is.EqualTo(-4.5f).Within(1e-4f));
            Assert.That(layout.ToGameX(900f), Is.EqualTo(4.5f).Within(1e-4f));
            Assert.That(layout.ToGameY(1000f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(layout.ToGameY(1800f), Is.EqualTo(8f).Within(1e-4f));
            Assert.That(layout.ToGameY(2000f), Is.EqualTo(8f).Within(1e-4f), "黑邊裡的點夾到邊緣");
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
        private static TimeWarp Create() => new TimeWarp(new EffectsBalance { hitStopSeconds = 0.1f, slowMotionSeconds = 0.4f, slowMotionScale = 0.25f, finisherSeconds = 0.6f, finisherScale = 0.2f });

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
        public void Finisher_SlowsWithItsOwnNumbers_ThenRecovers()
        {
            TimeWarp warp = Create();
            Assert.That(warp.IsFinishing, Is.False);

            warp.TriggerFinisher();

            Assert.That(warp.IsFinishing, Is.True);
            Assert.That(warp.Apply(0.5f), Is.EqualTo(0.1f).Within(1e-5f));
            Assert.That(warp.IsFinishing, Is.True);
            // 還剩 0.1 秒慢動作，其餘恢復正常
            Assert.That(warp.Apply(0.2f), Is.EqualTo(0.12f).Within(1e-5f));
            Assert.That(warp.IsFinishing, Is.False);
            Assert.That(warp.Apply(0.1f), Is.EqualTo(0.1f));
        }

        [Test]
        public void BossInterrupt_IsNotAFinisher()
        {
            TimeWarp warp = Create();

            warp.Trigger();

            Assert.That(warp.IsFinishing, Is.False);
        }

        [Test]
        public void Reset_CancelsTheFinisher()
        {
            TimeWarp warp = Create();
            warp.TriggerFinisher();

            warp.Reset();

            Assert.That(warp.IsFinishing, Is.False);
            Assert.That(warp.Apply(0.02f), Is.EqualTo(0.02f));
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
