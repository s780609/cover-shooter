using System;
using System.IO;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class SmokeTests
    {
        [Test]
        public void BalanceFile_IsCopiedNextToTests()
        {
            Assert.That(File.Exists(Path.Combine(AppContext.BaseDirectory, "balance.json")), Is.True);
        }
    }
}
