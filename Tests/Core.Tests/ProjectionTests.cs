using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class ProjectionTests
    {
        private static void AssertPoint(ScreenPoint actual, float x, float y, float scale)
        {
            Assert.That(actual.X, Is.EqualTo(x).Within(1e-4f));
            Assert.That(actual.Y, Is.EqualTo(y).Within(1e-4f));
            Assert.That(actual.Scale, Is.EqualTo(scale).Within(1e-4f));
        }

        [Test]
        public void Projection_Endpoints_MatchSpec()
        {
            AssertPoint(Projection.ToScreen(5f, 1f), 3f, 2.5f, 0.4f);
            AssertPoint(Projection.ToScreen(5f, 0f), 5f, -2f, 1f);
        }

        [Test]
        public void Projection_Midpoint_IsLinear()
        {
            AssertPoint(Projection.ToScreen(5f, 0.5f), 4f, 0.25f, 0.7f);
        }
    }
}
