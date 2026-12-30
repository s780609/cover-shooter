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
        /// <summary>有分上下半身時的下半身，一格對一格；沒分就是 null。</summary>
        public readonly Sprite[] Lower;

        public Clip(Sprite[] frames, float[] durations, Sprite[] lower = null)
        {
            Frames = frames;
            Lower = lower;
            Durations = durations;
        }

        public Sprite Looping(float seconds) => Frames[LoopingFrame(seconds)];

        public int LoopingFrame(float seconds) => Math.Min(Frames.Length - 1, FrameClock.Looping(Durations, seconds));

        public Sprite Once(float progress) => Frames[Math.Min(Frames.Length - 1, FrameClock.Once(Durations, progress))];
    }

    /// <summary>
    /// 一個角色：Assets/StreamingAssets/Characters/名稱/ 裡的圖片，和可有可無的 character.json。
    /// 動作在 PlayerView 和 ReloadMotion，這裡只管長相和關節位置。
    /// </summary>
    public sealed class CharacterSkin
    {
        public const string Default = ArtPaths.DefaultCharacter;

        public readonly CharacterRig Rig;
        /// <summary>peek 一定有；沒有 fire 圖時 Fire 是 null；沒有 duck 圖時 Duck 就是 Peek；Reload 沒有就是 null。</summary>
        public readonly Clip Peek, Fire, Duck, Reload;
        public readonly bool HasOwnDuck;
        public readonly Sprite UpperArm, Forearm, Gun, Magazine;
        /// <summary>槍口火光和彈殼；角色沒放圖就用內建的。</summary>
        public readonly Sprite MuzzleFlash, Shell;
        /// <summary>peek 在遊戲裡的高度，還沒乘上 Rig.scale。</summary>
        public readonly float Height;

        /// <summary>下半身往上多留多少（遊戲單位）。</summary>
        private const float WaistOverlap = 0.12f;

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
            Peek = Body("peek", rig.peek, drawn ? Figures.PlayerPeeking : (Func<Drawing>)null, rig.bend > 0f);
            Fire = Body("fire", rig.fire, null, rig.bend > 0f);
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
            if (name != Default && ArtFiles.Texture(Path(name, "peek")) == null && ArtFiles.Text(Sheet(name, "peek")) == null)
            {
                // 這行只會出現在瀏覽器的主控台，用英文才不必把字加進遊戲字型
                Debug.LogWarning("Character '" + name + "' not found, using " + Default);
                name = Default;
            }
            string json = ArtFiles.Text(Path(name, "character"));
            var rig = new CharacterRig();
            if (json != null)
                JsonUtility.FromJsonOverwrite(json, rig);
            return new CharacterSkin(name, rig);
        }

        private static string Path(string name, string file) => "Characters/" + name + "/" + file;

        /// <summary>GIF 在部署時轉成的格子圖和說明。</summary>
        private static string Sheet(string name, string file) => "Generated/Characters/" + name + "/" + file;

        private float SourceHeight(string file)
        {
            string info = ArtFiles.Text(Sheet(name, file));
            if (info != null)
                return Mathf.Max(1, JsonUtility.FromJson<SheetInfo>(info).sourceHeight);
            Texture2D texture = ArtFiles.Texture(Path(name, file));
            // 用程式畫的備用圖時，比例在 Drawn 裡另外算
            return texture != null ? texture.height : 128f * Height;
        }

        /// <summary>這張圖的原圖每單位幾個像素。</summary>
        private float Scale(PartRig rig, float sourceHeight) =>
            rig.height > 0f ? sourceHeight / rig.height : pixelsPerUnit;

        private Clip Body(string file, PartRig rig, Func<Drawing> builtIn, bool split = false)
        {
            string json = ArtFiles.Text(Sheet(name, file));
            Texture2D sheet = json == null ? null : ArtFiles.Texture(Sheet(name, file));
            if (sheet != null)
                return Animated(sheet, JsonUtility.FromJson<SheetInfo>(json), rig, split);

            Texture2D texture = split ? ArtFiles.Texture(Path(name, file)) : null;
            if (texture != null)
            {
                var whole = new Rect(0f, 0f, texture.width, texture.height);
                float perUnit = Scale(rig, texture.height);
                return new Clip(new[] { Half(texture, whole, rig, perUnit, true) }, new[] { 1f }, new[] { Half(texture, whole, rig, perUnit, false) });
            }
            Sprite still = Part(file, rig, builtIn);
            return still == null ? null : new Clip(new[] { still }, new[] { 1f });
        }

        private Clip Animated(Texture2D sheet, SheetInfo info, PartRig rig, bool split)
        {
            // 格子太多時每格會被縮小，所以要照縮小後的大小換算
            float shrink = info.frameHeight / (float)Mathf.Max(1, info.sourceHeight);
            float perUnit = Scale(rig, info.sourceHeight) * shrink;
            int cellWidth = info.frameWidth + info.padding * 2, cellHeight = info.frameHeight + info.padding * 2;
            var pivot = new Vector2(rig.pivotX, rig.pivotY);

            var frames = new Sprite[info.count];
            Sprite[] lower = split ? new Sprite[info.count] : null;
            for (int i = 0; i < info.count; i++)
            {
                // 格子從左上角開始排，貼圖座標從左下角算
                float x = i % info.columns * cellWidth + info.padding;
                float y = sheet.height - (i / info.columns + 1) * cellHeight + info.padding;
                var cell = new Rect(x, y, info.frameWidth, info.frameHeight);
                if (split)
                {
                    frames[i] = Half(sheet, cell, rig, perUnit, true);
                    lower[i] = Half(sheet, cell, rig, perUnit, false);
                }
                else
                    frames[i] = Sprite.Create(sheet, cell, pivot, perUnit, 0, SpriteMeshType.FullRect, Vector4.zero);
            }
            return new Clip(frames, info.durations, lower);
        }

        /// <summary>
        /// 從腰切出上半身或下半身。兩半共用同一個對位點，不轉的時候拼起來和整張圖一樣；
        /// 下半身往上多留一截藏在上半身後面，上半身轉動時才不會露出縫。
        /// </summary>
        private Sprite Half(Texture2D texture, Rect cell, PartRig rig, float perUnit, bool upper)
        {
            float pivotY = rig.pivotY * cell.height;
            float waist = Mathf.Clamp(Mathf.Round(pivotY + Rig.waistY * perUnit), 1f, cell.height - 1f);
            float from = upper ? waist : 0f;
            float to = upper ? cell.height : Mathf.Min(cell.height, Mathf.Round(waist + WaistOverlap * perUnit));
            return Sprite.Create(texture, new Rect(cell.x, cell.y + from, cell.width, to - from),
                new Vector2(rig.pivotX, (pivotY - from) / (to - from)), perUnit, 0, SpriteMeshType.FullRect, Vector4.zero);
        }

        private Sprite Part(string file, PartRig rig, Func<Drawing> builtIn)
        {
            Texture2D texture = ArtFiles.Texture(Path(name, file));
            if (texture == null)
                return builtIn == null ? null : ShapeFactory.Figure("player/" + file, builtIn, 128f);
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(rig.pivotX, rig.pivotY), Scale(rig, texture.height), 0, SpriteMeshType.FullRect, Vector4.zero);
        }
    }
}
