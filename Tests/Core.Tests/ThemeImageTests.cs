using System.IO;
using System.Linq;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    /// <summary>主角以外可以用 PNG 換掉的圖：清單本身、資料夾裡的檔案、說明文件三邊要一致。</summary>
    public class ThemeImageTests
    {
        internal static string Root()
        {
            var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "Assets", "StreamingAssets")))
                folder = folder.Parent;
            Assert.That(folder, Is.Not.Null, "找不到 Assets/StreamingAssets");
            return folder.FullName;
        }

        [Test]
        public void EveryImage_HasAUniqueNameAndASensibleSize()
        {
            Assert.That(ThemeImages.All.Select(i => i.Name), Is.Unique);
            foreach (ThemeImage image in ThemeImages.All)
            {
                Assert.That(image.Name, Does.Match("^[a-zA-Z0-9_]+$"), image.Name);
                Assert.That(image.Height, Is.GreaterThan(0f), image.Name + " 高度");
                Assert.That(image.PivotX, Is.InRange(0f, 1f), image.Name + " pivotX");
                Assert.That(image.PivotY, Is.InRange(0f, 1f), image.Name + " pivotY");
            }
        }

        [Test]
        public void EveryUpgrade_HasAnIconSlot()
        {
            foreach (string id in Upgrades.Ids)
                Assert.That(ThemeImages.All, Does.Contain(ThemeImages.Icon(id)), id);
        }

        [Test]
        public void Cover_HasOneImagePerStage()
        {
            Assert.That(Enumerable.Range(0, 4).Select(stage => ThemeImages.Cover(stage).Name),
                Is.EqualTo(new[] { "cover_0", "cover_1", "cover_2", "cover_3" }));
        }

        [Test]
        public void BossParts_SitOnTheWeakPoint()
        {
            // Boss 的對位點要讓弱點落在說明文件寫的位置：由上往下 34%
            Balance balance = TestBalance.FromFile();
            float fromTop = 1f - ThemeImages.Boss.PivotY - balance.boss.weakPointOffsetY / ThemeImages.Boss.Height;
            Assert.That(fromTop, Is.EqualTo(0.343f).Within(0.005f));
            Assert.That(ThemeImages.BossReels.Height / 2f, Is.GreaterThanOrEqualTo(balance.boss.weakPointRadius), "轉輪的圖要蓋住整個弱點");
        }

        [Test]
        public void NoArtIsLeftInTheOldFolder()
        {
            // 放在 Resources 的圖會被打包進遊戲：遊戲不會去讀它，還會讓每次換圖都要重新建置
            foreach (string name in new[] { "Themes", "Characters", "character.json" })
            {
                string old = Path.Combine(Root(), "Assets", "Resources", name);
                Assert.That(Directory.Exists(old) || File.Exists(old), Is.False,
                    $"Assets/Resources/{name} 已經搬到 Assets/StreamingAssets/{name}，圖片請放到新的位置");
            }
        }

        [Test]
        public void ThemeFolder_HoldsOnlyKnownPngs()
        {
            string folder = Path.Combine(Root(), "Assets", "StreamingAssets", ThemeImages.Folder);
            Assert.That(Directory.Exists(folder), Is.True, folder);
            string[] known = ThemeImages.All.Select(i => i.Name + ".png").ToArray();
            foreach (string path in Directory.GetFiles(folder))
            {
                string file = Path.GetFileName(path);
                if (file == ".gitkeep" || file == "theme.json")
                    continue;
                Assert.That(known, Does.Contain(file), $"{ThemeImages.Folder}/{file} 不是遊戲會讀的檔名（大小寫也要一樣），可用的檔名在 docs/assets.md");
            }
        }

        [Test]
        public void AssetList_MentionsEveryImage()
        {
            string text = File.ReadAllText(Path.Combine(Root(), "docs", "assets.md"));
            foreach (ThemeImage image in ThemeImages.All)
                Assert.That(text, Does.Contain("`" + image.Name + ".png`"), image.Name);
        }
    }
}
