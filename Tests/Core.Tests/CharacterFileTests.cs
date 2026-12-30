using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    /// <summary>檢查 Assets/StreamingAssets/Characters 底下的每個角色資料夾。</summary>
    public class CharacterFileTests
    {
        private static readonly string[] Parts = { "upper_arm", "forearm", "gun", "magazine", "muzzle_flash", "shell" };
        /// <summary>整個身體的圖，可以是 PNG 或 GIF。</summary>
        private static readonly string[] Bodies = { "peek", "fire", "duck", "reload" };
        private static readonly string[] DefaultImages = { "peek", "duck", "upper_arm", "forearm", "gun", "magazine" };
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            IncludeFields = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        };

        private static string ResourcesFolder()
        {
            var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "Assets", "StreamingAssets")))
                folder = folder.Parent;
            Assert.That(folder, Is.Not.Null, "找不到 Assets/StreamingAssets");
            return Path.Combine(folder.FullName, "Assets", "StreamingAssets");
        }

        private static IEnumerable<string> Folders() => Directory.GetDirectories(Path.Combine(ResourcesFolder(), "Characters"));

        private static CharacterRig Rig(string folder) =>
            JsonSerializer.Deserialize<CharacterRig>(File.ReadAllText(Path.Combine(folder, "character.json")), Options);

        private static bool HasPeek(string folder) =>
            File.Exists(Path.Combine(folder, "peek.png")) || File.Exists(Path.Combine(folder, "peek.gif"));

        [Test]
        public void ChosenCharacter_Exists()
        {
            string text = File.ReadAllText(Path.Combine(ResourcesFolder(), "character.json"));
            string name = JsonSerializer.Deserialize<CharacterChoice>(text, Options).use;
            string folder = Path.Combine(ResourcesFolder(), "Characters", name ?? "");

            Assert.That(name, Is.Not.Null.And.Not.Empty, "character.json 要有 use");
            Assert.That(name.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'), Is.True, "角色名稱只能用英數字、- 和 _");
            Assert.That(HasPeek(folder), Is.True, $"Characters/{name} 裡沒有 peek.png 或 peek.gif");
        }

        [Test]
        public void EveryCharacter_HasValidSettings()
        {
            foreach (string folder in Folders())
            {
                string name = Path.GetFileName(folder);
                Assert.That(HasPeek(folder), Is.True, $"{name} 少了 peek.png 或 peek.gif");
                // character.json 可有可無，有的話內容要合理
                if (!File.Exists(Path.Combine(folder, "character.json")))
                    continue;
                CharacterRig rig = Rig(folder);
                Assert.Multiple(() =>
                {
                    Assert.That(rig.scale, Is.GreaterThan(0f), $"{name} scale");
                    Assert.That(rig.upperArmLength, Is.GreaterThan(0f), $"{name} upperArmLength");
                    Assert.That(rig.forearmLength, Is.GreaterThan(0f), $"{name} forearmLength");
                    foreach ((string part, PartRig value) in new[]
                    {
                        ("peek", rig.peek), ("fire", rig.fire), ("duck", rig.duck), ("reload", rig.reload), ("upperArm", rig.upperArm),
                        ("forearm", rig.forearm), ("gun", rig.gun), ("magazine", rig.magazine),
                        ("muzzleFlash", rig.muzzleFlash), ("shell", rig.shell),
                    })
                    {
                        Assert.That(value.height, Is.GreaterThanOrEqualTo(0f), $"{name} {part}.height");
                        Assert.That(value.pivotX, Is.InRange(0f, 1f), $"{name} {part}.pivotX");
                        Assert.That(value.pivotY, Is.InRange(0f, 1f), $"{name} {part}.pivotY");
                    }
                });
            }
        }

        [Test]
        public void EveryCharacter_UsesOnlyKnownFileNames()
        {
            foreach (string folder in Folders())
            {
                string name = Path.GetFileName(folder);
                foreach (string path in Directory.GetFiles(folder))
                {
                    string file = Path.GetFileName(path), slot = Path.GetFileNameWithoutExtension(path);
                    string extension = Path.GetExtension(path).ToLowerInvariant();
                    if (file == "character.json")
                        continue;
                    Assert.That(extension, Is.EqualTo(".png").Or.EqualTo(".gif"), $"{name}/{file}：只能放 PNG、GIF 和 character.json");
                    if (extension == ".gif")
                        Assert.That(Bodies, Does.Contain(slot), $"{name}/{file} 不是遊戲會讀的檔名，GIF 可用的是：{string.Join("、", Bodies)}");
                    else
                        Assert.That(Bodies.Concat(Parts), Does.Contain(slot),
                            $"{name}/{file} 不是遊戲會讀的檔名，可用的是：{string.Join("、", Bodies.Concat(Parts))}");
                }
                foreach (string body in Bodies)
                    Assert.That(File.Exists(Path.Combine(folder, body + ".png")) && File.Exists(Path.Combine(folder, body + ".gif")), Is.False,
                        $"{name}：{body}.png 和 {body}.gif 只能留一個");
            }
        }

        [Test]
        public void DefaultCharacter_HasEveryImage()
        {
            string folder = Path.Combine(ResourcesFolder(), "Characters", "bunny");
            foreach (string image in DefaultImages)
                Assert.That(File.Exists(Path.Combine(folder, image + ".png")), Is.True, image + ".png");
        }

        [Test]
        public void DefaultCharacter_CanReachEverythingWhileReloading()
        {
            AssertCanReach(Rig(Path.Combine(ResourcesFolder(), "Characters", "bunny")));
        }

        [Test]
        public void CharacterWithoutSettings_CanReachEverythingWhileReloading()
        {
            AssertCanReach(new CharacterRig());
        }

        private static void AssertCanReach(CharacterRig rig)
        {
            float longest = 0f;
            for (float p = 0f; p <= 1f; p += 0.004f)
            {
                ReloadPose pose = ReloadMotion.At(rig, p);
                float dx = pose.HandX - rig.shoulder.x, dy = pose.HandY - rig.shoulder.y;
                longest = Math.Max(longest, (float)Math.Sqrt(dx * dx + dy * dy));
            }
            // 手臂完全打直時手肘會抖，所以要留一點彎曲
            Assert.That(longest, Is.LessThan(rig.upperArmLength + rig.forearmLength - 0.03f));
        }
    }
}
