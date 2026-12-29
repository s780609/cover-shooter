using System;
using CoverShooter.Art;
using CoverShooter.Core;
using UnityEngine;

namespace CoverShooter.Game
{
    /// <summary>一段身體動畫；靜態圖就是只有一格。</summary>
    public sealed class Clip
    {
        public readonly Sprite[] Frames;
        public readonly float[] Durations;

        public Clip(Sprite[] frames, float[] durations)
        {
            Frames = frames;
            Durations = durations;
        }

        public Sprite Looping(float seconds) => Frames[Math.Min(Frames.Length - 1, FrameClock.Looping(Durations, seconds))];

        public Sprite Once(float progress) => Frames[Math.Min(Frames.Length - 1, FrameClock.Once(Durations, progress))];
    }

    /// <summary>
    /// 一個角色：Assets/Resources/Characters/名稱/ 裡的圖片，和可有可無的 character.json。
    /// 動作在 PlayerView 和 ReloadMotion，這裡只管長相和關節位置。
    /// </summary>
    public sealed class CharacterSkin
    {
        public const string Default = "bunny";

        public readonly CharacterRig Rig;
        /// <summary>peek 一定有；沒有 duck 圖時 Duck 就是 Peek；Reload 沒有就是 null。</summary>
        public readonly Clip Peek, Duck, Reload;
        public readonly bool HasOwnDuck;
        public readonly Sprite UpperArm, Forearm, Gun, Magazine;
        /// <summary>槍口火光和彈殼；角色沒放圖就用內建的。</summary>
        public readonly Sprite MuzzleFlash, Shell;
        /// <summary>peek 在遊戲裡的高度，還沒乘上 Rig.scale。</summary>
        public readonly float Height;

        private readonly string name;
        /// <summary>原圖每個遊戲單位幾個像素；沒指定高度的圖都照 peek 的比例。</summary>
        private readonly float pixelsPerUnit;

        private CharacterSkin(string name, CharacterRig rig)
        {
            this.name = name;
            Rig = rig;
            // 預設角色的圖片萬一讀不到，就用程式畫的同一套圖
            bool drawn = name == Default;

            Height = rig.peek.height > 0f ? rig.peek.height : CharacterRig.DefaultHeight;
            pixelsPerUnit = SourceHeight("peek") / Height;
            Peek = Body("peek", rig.peek, drawn ? Figures.PlayerPeeking : (Func<Drawing>)null);
            Clip duck = Body("duck", rig.duck, drawn ? Figures.PlayerDucking : (Func<Drawing>)null);
            HasOwnDuck = duck != null;
            Duck = duck ?? Peek;
            Reload = Body("reload", rig.reload, null);
            UpperArm = Part("upper_arm", rig.upperArm, drawn ? Figures.PlayerUpperArm : (Func<Drawing>)null);
            Forearm = Part("forearm", rig.forearm, drawn ? Figures.PlayerForearm : (Func<Drawing>)null);
            Gun = Part("gun", rig.gun, drawn ? Figures.PlayerGun : (Func<Drawing>)null);
            Magazine = Part("magazine", rig.magazine, drawn ? Figures.PlayerMagazine : (Func<Drawing>)null);
            MuzzleFlash = Part("muzzle_flash", rig.muzzleFlash, Figures.MuzzleFlash);
            Shell = Part("shell", rig.shell, Figures.Shell);
        }

        /// <summary>找不到這個角色就改用預設角色。</summary>
        public static CharacterSkin Load(string name)
        {
            if (name != Default && Resources.Load<Texture2D>(Path(name, "peek")) == null && Resources.Load<TextAsset>(Sheet(name, "peek")) == null)
            {
                // 這行只會出現在瀏覽器的主控台，用英文才不必把字加進遊戲字型
                Debug.LogWarning("Character '" + name + "' not found, using " + Default);
                name = Default;
            }
            TextAsset json = Resources.Load<TextAsset>(Path(name, "character"));
            var rig = new CharacterRig();
            if (json != null)
                JsonUtility.FromJsonOverwrite(json.text, rig);
            return new CharacterSkin(name, rig);
        }

        private static string Path(string name, string file) => "Characters/" + name + "/" + file;

        /// <summary>GIF 在建置時轉成的格子圖和說明。</summary>
        private static string Sheet(string name, string file) => "Generated/Characters/" + name + "/" + file;

        private float SourceHeight(string file)
        {
            TextAsset info = Resources.Load<TextAsset>(Sheet(name, file));
            if (info != null)
                return Mathf.Max(1, JsonUtility.FromJson<SheetInfo>(info.text).sourceHeight);
            Texture2D texture = Resources.Load<Texture2D>(Path(name, file));
            // 用程式畫的備用圖時，比例在 Drawn 裡另外算
            return texture != null ? texture.height : 128f * Height;
        }

        /// <summary>這張圖的原圖每單位幾個像素。</summary>
        private float Scale(PartRig rig, float sourceHeight) =>
            rig.height > 0f ? sourceHeight / rig.height : pixelsPerUnit;

        private Clip Body(string file, PartRig rig, Func<Drawing> builtIn)
        {
            TextAsset json = Resources.Load<TextAsset>(Sheet(name, file));
            Texture2D sheet = json == null ? null : Resources.Load<Texture2D>(Sheet(name, file));
            if (sheet != null)
                return Animated(sheet, JsonUtility.FromJson<SheetInfo>(json.text), rig);

            Sprite still = Part(file, rig, builtIn);
            return still == null ? null : new Clip(new[] { still }, new[] { 1f });
        }

        private Clip Animated(Texture2D sheet, SheetInfo info, PartRig rig)
        {
            // 格子太多時每格會被縮小，所以要照縮小後的大小換算
            float shrink = info.frameHeight / (float)Mathf.Max(1, info.sourceHeight);
            float perUnit = Scale(rig, info.sourceHeight) * shrink;
            int cellWidth = info.frameWidth + info.padding * 2, cellHeight = info.frameHeight + info.padding * 2;
            var pivot = new Vector2(rig.pivotX, rig.pivotY);

            var frames = new Sprite[info.count];
            for (int i = 0; i < info.count; i++)
            {
                // 格子從左上角開始排，貼圖座標從左下角算
                float x = i % info.columns * cellWidth + info.padding;
                float y = sheet.height - (i / info.columns + 1) * cellHeight + info.padding;
                frames[i] = Sprite.Create(sheet, new Rect(x, y, info.frameWidth, info.frameHeight),
                    pivot, perUnit, 0, SpriteMeshType.FullRect, Vector4.zero);
            }
            return new Clip(frames, info.durations);
        }

        private Sprite Part(string file, PartRig rig, Func<Drawing> builtIn)
        {
            Texture2D texture = Resources.Load<Texture2D>(Path(name, file));
            if (texture == null)
                return builtIn == null ? null : ShapeFactory.Figure("player/" + file, builtIn, 128f);
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(rig.pivotX, rig.pivotY), Scale(rig, texture.height), 0, SpriteMeshType.FullRect, Vector4.zero);
        }
    }
}
