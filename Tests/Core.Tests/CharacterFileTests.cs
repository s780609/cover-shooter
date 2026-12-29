using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CoverShooter.Core;
using NUnit.Framework;

namespace CoverShooter.Tests
{
    /// <summary>檢查 Assets/Resources/Characters 底下的每個角色資料夾。</summary>
    public class CharacterFileTests
    {
        private static readonly string[] Images = { "peek", "duck", "upper_arm", "forearm", "gun", "magazine" };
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
            while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "Assets", "Resources")))
                folder = folder.Parent;
            Assert.That(folder, Is.Not.Null, "找不到 Assets/Resources");
            return Path.Combine(folder.FullName, "Assets", "Resources");
        }

        private static IEnumerable<string> Folders() => Directory.GetDirectories(Path.Combine(ResourcesFolder(), "Characters"));

        private static CharacterRig Rig(string folder) =>
            JsonSerializer.Deserialize<CharacterRig>(File.ReadAllText(Path.Combine(folder, "character.json")), Options);

        [Test]
        public void ChosenCharacter_Exists()
        {
            string text = File.ReadAllText(Path.Combine(ResourcesFolder(), "character.json"));
            string name = JsonSerializer.Deserialize<CharacterChoice>(text, Options).use;
            string folder = Path.Combine(ResourcesFolder(), "Characters", name ?? "");

            Assert.That(name, Is.Not.Null.And.Not.Empty, "character.json 要有 use");
            Assert.That(name.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'), Is.True, "角色名稱只能用英數字、- 和 _");
            Assert.That(File.Exists(Path.Combine(folder, "character.json")), Is.True, $"Characters/{name}/character.json 不存在");
            Assert.That(File.Exists(Path.Combine(folder, "peek.png")), Is.True, $"Characters/{name}/peek.png 不存在");
        }

        [Test]
        public void EveryCharacter_HasValidSettings()
        {
            foreach (string folder in Folders())
            {
                string name = Path.GetFileName(folder);
                Assert.That(File.Exists(Path.Combine(folder, "character.json")), Is.True, $"{name} 少了 character.json");
                Assert.That(File.Exists(Path.Combine(folder, "peek.png")), Is.True, $"{name} 少了 peek.png");
                CharacterRig rig = Rig(folder);
                Assert.Multiple(() =>
                {
                    Assert.That(rig.scale, Is.GreaterThan(0f), $"{name} scale");
                    Assert.That(rig.upperArmLength, Is.GreaterThan(0f), $"{name} upperArmLength");
                    Assert.That(rig.forearmLength, Is.GreaterThan(0f), $"{name} forearmLength");
                    foreach ((string part, PartRig value) in new[]
                    {
                        ("peek", rig.peek), ("duck", rig.duck), ("upperArm", rig.upperArm),
                        ("forearm", rig.forearm), ("gun", rig.gun), ("magazine", rig.magazine),
                    })
                    {
                        Assert.That(value.height, Is.GreaterThan(0f), $"{name} {part}.height");
                        Assert.That(value.pivotX, Is.InRange(0f, 1f), $"{name} {part}.pivotX");
                        Assert.That(value.pivotY, Is.InRange(0f, 1f), $"{name} {part}.pivotY");
                    }
                });
            }
        }

        [Test]
        public void EveryCharacter_UsesOnlyKnownImageNames()
        {
            foreach (string folder in Folders())
            {
                foreach (string file in Directory.GetFiles(folder, "*.png"))
                    Assert.That(Images, Does.Contain(Path.GetFileNameWithoutExtension(file)),
                        $"{Path.GetFileName(folder)}/{Path.GetFileName(file)} 不是遊戲會讀的檔名，可用的是：{string.Join("、", Images)}");
            }
        }

        [Test]
        public void DefaultCharacter_HasEveryImage()
        {
            string folder = Path.Combine(ResourcesFolder(), "Characters", "bunny");
            foreach (string image in Images)
                Assert.That(File.Exists(Path.Combine(folder, image + ".png")), Is.True, image + ".png");
        }

        [Test]
        public void DefaultCharacter_CanReachEverythingWhileReloading()
        {
            CharacterRig rig = Rig(Path.Combine(ResourcesFolder(), "Characters", "bunny"));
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
