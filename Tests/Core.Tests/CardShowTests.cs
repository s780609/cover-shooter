using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class CardShowTests
    {
        private static CardShow Dealt()
        {
            var show = new CardShow();
            show.Begin();
            return show;
        }

        private static CardShow Revealed()
        {
            CardShow show = Dealt();
            show.Update(CardShow.RevealSeconds);
            return show;
        }

        [Test]
        public void CardsAreDealtFaceDown()
        {
            CardShow show = Dealt();

            for (int i = 0; i < CardShow.Count; i++)
            {
                Assert.That(show.Pose(i).FaceUp, Is.False);
                Assert.That(show.Pose(i).Width, Is.EqualTo(1f).Within(1e-4f));
            }
            Assert.That(show.CanPick, Is.False, "還沒翻開不能選，不然等於盲選");
        }

        [Test]
        public void CardsFlipOpenOneAfterAnother()
        {
            CardShow show = Dealt();

            show.Update(CardShow.FlipSeconds / 2f);
            Assert.That(show.Pose(0).Width, Is.EqualTo(0f).Within(1e-3f), "翻到一半剛好側面");
            Assert.That(show.Pose(1).Width, Is.GreaterThan(show.Pose(0).Width));
            Assert.That(show.Pose(2).Width, Is.EqualTo(1f).Within(1e-4f));

            show.Update(CardShow.RevealSeconds);
            for (int i = 0; i < CardShow.Count; i++)
            {
                Assert.That(show.Pose(i).FaceUp, Is.True);
                Assert.That(show.Pose(i).Width, Is.EqualTo(1f).Within(1e-4f));
            }
            Assert.That(show.CanPick, Is.True);
        }

        [Test]
        public void PickingBeforeTheCardsAreOpen_DoesNothing()
        {
            CardShow show = Dealt();

            Assert.That(show.Pick(1), Is.False);
            Assert.That(show.Picked, Is.EqualTo(-1));
        }

        [Test]
        public void ThePickedCardSpinsOnce_AndTheOthersBurn()
        {
            CardShow show = Revealed();

            Assert.That(show.Pick(1), Is.True);
            Assert.That(show.Pick(2), Is.False, "選了就不能改");

            bool sawBack = false;
            float lastBurn = 0f;
            for (float t = 0f; t < CardShow.PickSeconds; t += 0.01f)
            {
                show.Update(0.01f);
                sawBack |= !show.Pose(1).FaceUp;
                Assert.That(show.Pose(1).Burn, Is.EqualTo(0f));
                Assert.That(show.Pose(0).Burn, Is.GreaterThanOrEqualTo(lastBurn), "燒掉只會越來越多");
                Assert.That(show.Pose(0).Burn, Is.EqualTo(show.Pose(2).Burn));
                lastBurn = show.Pose(0).Burn;
            }

            Assert.That(sawBack, Is.True, "選中的牌要轉一整圈，中途會看到牌背");
            Assert.That(show.Pose(1).FaceUp, Is.True, "最後正面朝上");
            Assert.That(show.Pose(1).Lift, Is.GreaterThan(0f), "選中的牌放大一點");
            Assert.That(show.Pose(0).Burn, Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void TheShowIsOver_OnlyAfterThePickHasPlayedOut()
        {
            CardShow show = Revealed();
            Assert.That(show.IsDone, Is.False);

            show.Pick(0);
            show.Update(CardShow.PickSeconds / 2f);
            Assert.That(show.IsDone, Is.False);

            show.Update(CardShow.PickSeconds);
            Assert.That(show.IsDone, Is.True);
        }

        [Test]
        public void Begin_DealsAFreshHand()
        {
            CardShow show = Revealed();
            show.Pick(2);
            show.Update(CardShow.PickSeconds);

            show.Begin();

            Assert.That(show.Picked, Is.EqualTo(-1));
            Assert.That(show.IsDone, Is.False);
            Assert.That(show.Pose(2).FaceUp, Is.False);
            Assert.That(show.Pose(0).Burn, Is.EqualTo(0f));
        }
    }
}
