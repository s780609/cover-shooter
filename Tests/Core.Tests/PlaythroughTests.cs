using System;
using System.Collections.Generic;
using System.Linq;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    /// <summary>
    /// 用 balance.json 的實際數值自動玩 20 局，守住「好不好玩」的底線。
    /// 不過時請調 balance.json，不要放寬這裡的標準。
    /// </summary>
    public class PlaythroughTests
    {
        private const int Runs = 20;

        private static List<RunResult> Play(Func<Bot> create)
        {
            List<RunResult> results = Enumerable.Range(1, Runs).AsParallel().AsOrdered()
                .Select(seed => create().Play(seed)).ToList();
            foreach (RunResult r in results)
                TestContext.WriteLine($"{(r.Won ? "贏" : "輸")} 第 {r.WaveReached} 波 {r.Seconds,4:0} 秒 生命 {r.Health,3:0} 掩體 {r.Cover,3:0}");
            TestContext.WriteLine($"勝場 {results.Count(r => r.Won)}/{Runs}");
            return results;
        }

        [Test]
        public void AlwaysHolding_NeverWins()
        {
            List<RunResult> results = Play(() => new HoldingBot());

            Assert.That(results.Count(r => r.Won), Is.EqualTo(0));
            Assert.That(results.All(r => r.Seconds < 600f), Is.True, "要真的輸掉，不能卡住");
        }

        [Test]
        public void PeekAndDuck_UsuallyWins()
        {
            Assert.That(Play(() => new PeekAndDuckBot()).Count(r => r.Won), Is.GreaterThanOrEqualTo(14));
        }

        [Test]
        public void WinningRun_LastsThreeToSevenMinutes()
        {
            List<float> wins = Play(() => new PeekAndDuckBot()).Where(r => r.Won).Select(r => r.Seconds).OrderBy(s => s).ToList();

            Assert.That(wins, Is.Not.Empty);
            Assert.That(wins[wins.Count / 2], Is.InRange(180f, 420f));
        }

        [Test]
        public void NeverDodging_WinsMuchLessThanPeekAndDuck()
        {
            int reckless = Play(() => new PeekAndDuckBot(dodgeChance: 0f)).Count(r => r.Won);
            int careful = Play(() => new PeekAndDuckBot()).Count(r => r.Won);

            Assert.That(reckless, Is.LessThanOrEqualTo(careful / 2), "閃不閃攻擊要有明顯差別，縮回掩體才有意義");
        }
    }
}
