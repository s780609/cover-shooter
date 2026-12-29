using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class FrameClockTests
    {
        private static readonly float[] Durations = { 0.1f, 0.2f, 0.1f };

        [TestCase(0f, 0)]
        [TestCase(0.05f, 0)]
        [TestCase(0.15f, 1)]
        [TestCase(0.29f, 1)]
        [TestCase(0.35f, 2)]
        [TestCase(0.45f, 0)]
        [TestCase(1.35f, 1)]
        public void Looping_PicksTheFrameByItsOwnDuration_AndWraps(float seconds, int expected)
        {
            Assert.That(FrameClock.Looping(Durations, seconds), Is.EqualTo(expected));
        }

        [TestCase(0f, 0)]
        [TestCase(0.2f, 0)]
        [TestCase(0.5f, 1)]
        [TestCase(0.8f, 2)]
        [TestCase(1f, 2)]
        [TestCase(1.5f, 2)]
        [TestCase(-1f, 0)]
        public void Once_SpreadsTheWholeAnimationOverTheProgress(float progress, int expected)
        {
            Assert.That(FrameClock.Once(Durations, progress), Is.EqualTo(expected));
        }

        [Test]
        public void NoFramesOrNoTime_IsTheFirstFrame()
        {
            Assert.That(FrameClock.Looping(new float[0], 3f), Is.EqualTo(0));
            Assert.That(FrameClock.Looping(null, 3f), Is.EqualTo(0));
            Assert.That(FrameClock.Looping(new[] { 0f, 0f }, 3f), Is.EqualTo(0));
            Assert.That(FrameClock.Once(new[] { 0f, 0f }, 0.7f), Is.EqualTo(0));
            Assert.That(FrameClock.Once(new[] { 0.5f }, 0.7f), Is.EqualTo(0));
        }
    }
}
