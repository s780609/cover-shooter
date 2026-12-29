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

        [TearDown]
        public void BackToLandscape() => Projection.Portrait = false;

        [Test]
        public void Landscape_IsTheDefault_AndTheStageIsNotMoved()
        {
            Assert.That(Projection.Portrait, Is.False);
            Assert.That(Projection.StageY, Is.EqualTo(0f));
        }

        [Test]
        public void Portrait_KeepsEveryEnemyInsideTheNarrowField()
        {
            Balance balance = TestBalance.FromFile();
            Projection.Portrait = true;

            foreach (EnemyBalance enemy in balance.enemies)
            {
                foreach (float depth in new[] { 0f, 0.5f, 1f })
                {
                    ScreenPoint p = Projection.ToScreen(balance.spawnHalfWidth, depth);
                    Assert.That(p.X + enemy.hitRadius * p.Scale, Is.LessThanOrEqualTo(4.5f), $"{enemy.kind} 深度 {depth} 的命中範圍超出畫面");
                }
            }
        }

        [Test]
        public void Portrait_EnemiesWalkFromBelowTheTopEdgeDownToTheCover()
        {
            Projection.Portrait = true;
            ScreenPoint far = Projection.ToScreen(0f, 1f), near = Projection.ToScreen(0f, 0f);

            Assert.That(far.Y, Is.InRange(3.5f, 5.5f), "最遠在畫面上方四分之一的交界線附近");
            Assert.That(near.Y, Is.EqualTo(-2f + Projection.StageY).Within(1e-4f), "最近和橫式一樣停在掩體前面");
            Assert.That(Projection.StageY, Is.InRange(-4f, -2.5f), "直式時主角和掩體往下移到畫面底部");
            Assert.That(far.Scale, Is.LessThan(near.Scale));
        }

        [Test]
        public void SwitchingBack_RestoresTheLandscapeShape()
        {
            Projection.Portrait = true;
            Projection.Portrait = false;

            AssertPoint(Projection.ToScreen(5f, 1f), 3f, 2.5f, 0.4f);
        }

        [Test]
        public void Projection_Midpoint_IsLinear()
        {
            AssertPoint(Projection.ToScreen(5f, 0.5f), 4f, 0.25f, 0.7f);
        }
    }
}
