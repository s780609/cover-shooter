using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    public class BackgroundFitTests
    {
        [Test]
        public void PictureDrawnToSpec_IsShownAsIs()
        {
            Assert.That(BackgroundFit.Fit(BackgroundFit.LandscapeLine, false).Split, Is.False);
            Assert.That(BackgroundFit.Fit(BackgroundFit.PortraitLine, true).Split, Is.False);
        }

        [Test]
        public void TheLineLandsWhereEnemiesWalkOut()
        {
            Assert.That(BackgroundFit.Fit(0.63f, false).LineY, Is.EqualTo(2.1f).Within(1e-3f));
            Assert.That(BackgroundFit.Fit(0.33f, true).LineY, Is.EqualTo(4f).Within(1e-3f));
        }

        [Test]
        public void LineTooLow_WallIsCroppedAndFloorIsStretchedToTheBottomEdge()
        {
            BackgroundParts parts = BackgroundFit.Fit(0.63f, false);

            Assert.That(parts.Split, Is.True);
            Assert.That(parts.WallScale, Is.EqualTo(1f), "牆比需要的高就裁掉上面，不壓扁");
            float floorHeight = (1f - 0.63f) * 9f * parts.FloorScale;
            Assert.That(parts.LineY - floorHeight, Is.EqualTo(-4.5f).Within(1e-3f));
        }

        [Test]
        public void LineTooHigh_WallIsStretchedToTheTopEdge()
        {
            BackgroundParts parts = BackgroundFit.Fit(0.1f, false);

            float wallHeight = 0.1f * 9f * parts.WallScale;
            Assert.That(parts.LineY + wallHeight, Is.EqualTo(4.5f).Within(1e-3f));
            float floorHeight = 0.9f * 9f * parts.FloorScale;
            Assert.That(parts.LineY - floorHeight, Is.EqualTo(-4.5f).Within(1e-3f));
        }

        [Test]
        public void NonsenseLine_IsIgnored()
        {
            Assert.That(BackgroundFit.Fit(0f, false).Split, Is.False);
            Assert.That(BackgroundFit.Fit(1f, false).Split, Is.False);
            Assert.That(BackgroundFit.Fit(-3f, true).Split, Is.False);
        }

        [Test]
        public void ThemeFile_SaysWhereTheLineIsInThePictures()
        {
            string path = System.IO.Path.Combine(ThemeImageTests.Root(), "Assets", "StreamingAssets", ThemeImages.Folder, "theme.json");
            var settings = System.Text.Json.JsonSerializer.Deserialize<ThemeSettings>(System.IO.File.ReadAllText(path),
                new System.Text.Json.JsonSerializerOptions
                {
                    IncludeFields = true,
                    UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
                });

            Assert.That(settings.horizon, Is.InRange(0.05f, 0.95f));
            Assert.That(settings.horizonPortrait, Is.InRange(0.05f, 0.95f));
        }
    }
}
