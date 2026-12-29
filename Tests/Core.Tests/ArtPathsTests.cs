using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class ArtPathsTests
    {
        [TestCase("Themes/casino/boss.png", true)]
        [TestCase("Themes/casino/theme.json", true)]
        [TestCase("Characters/bunny/PEEK.PNG", true)]
        [TestCase("character.json", true)]
        [TestCase("Characters/bunny-gif/peek.gif", false)]
        [TestCase("Themes/casino/.gitkeep", false)]
        [TestCase("art.json", false)]
        [TestCase("../secret.json", false)]
        [TestCase("/etc/passwd.json", false)]
        [TestCase("", false)]
        public void OnlyPngAndJsonInsideTheFolderAreRead(string file, bool wanted)
        {
            Assert.That(ArtPaths.IsWanted(file), Is.EqualTo(wanted));
        }

        [TestCase("Themes/casino/boss.png", "mychar", true)]
        [TestCase("character.json", "mychar", true)]
        [TestCase("Characters/mychar/peek.png", "mychar", true)]
        [TestCase("Generated/Characters/mychar/reload.png", "mychar", true)]
        [TestCase("Characters/bunny/peek.png", "mychar", true)]
        [TestCase("Characters/other/peek.png", "mychar", false)]
        [TestCase("Generated/Characters/other/reload.json", "mychar", false)]
        [TestCase("Characters/other/peek.png", null, false)]
        [TestCase("Characters/bunny/peek.png", null, true)]
        public void OtherCharactersAreNotDownloaded(string file, string character, bool needed)
        {
            Assert.That(ArtPaths.IsNeeded(file, character), Is.EqualTo(needed));
        }

        [Test]
        public void KeyIsThePathWithoutExtension()
        {
            Assert.That(ArtPaths.Key("Themes/casino/boss.png"), Is.EqualTo("Themes/casino/boss"));
            Assert.That(ArtPaths.Key("Characters/bunny/character.json"), Is.EqualTo("Characters/bunny/character"));
            Assert.That(ArtPaths.IsText("character.json"), Is.True);
            Assert.That(ArtPaths.IsText("Themes/casino/boss.png"), Is.False);
        }

        [Test]
        public void SheetsAndBackgroundsAreTreatedSpecially()
        {
            Assert.That(ArtPaths.IsSheet("Generated/Characters/bunny-gif/reload.png"), Is.True);
            Assert.That(ArtPaths.IsSheet("Characters/bunny/peek.png"), Is.False);
            Assert.That(ArtPaths.KeepsPixels("Themes/casino/boss.png"), Is.True);
            Assert.That(ArtPaths.KeepsPixels("Themes/casino/background.png"), Is.False);
            Assert.That(ArtPaths.KeepsPixels("Themes/casino/background_portrait.png"), Is.False);
            Assert.That(ArtPaths.KeepsPixels("Characters/bunny/gun.png"), Is.False);
        }

        [Test]
        public void TheDefaultCharacterExists()
        {
            string folder = System.IO.Path.Combine(ThemeImageTests.Root(), "Assets", "StreamingAssets", "Characters", ArtPaths.DefaultCharacter);
            Assert.That(System.IO.Directory.Exists(folder), Is.True, folder);
        }
    }
}
