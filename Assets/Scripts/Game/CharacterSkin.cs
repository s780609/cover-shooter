using System;
using CoverShooter.Art;
using CoverShooter.Core;
using UnityEngine;

namespace CoverShooter.Game
{
    /// <summary>
    /// 一個角色：Assets/Resources/Characters/名稱/ 裡的 character.json 和圖片。
    /// 動作在 PlayerView 和 ReloadMotion，這裡只管長相和關節位置。
    /// </summary>
    public sealed class CharacterSkin
    {
        public const string Default = "bunny";

        public readonly CharacterRig Rig;
        public readonly Sprite Peek, PeekWhite, Duck, DuckWhite, UpperArm, Forearm, Gun, Magazine;

        private CharacterSkin(string name, CharacterRig rig)
        {
            Rig = rig;
            // 預設角色的圖片萬一讀不到，就用程式畫的同一套圖
            bool drawn = name == Default;
            Peek = Part(name, "peek", rig.peek, drawn ? Figures.PlayerPeeking : (Func<Drawing>)null, out PeekWhite);
            Duck = Part(name, "duck", rig.duck, drawn ? Figures.PlayerDucking : (Func<Drawing>)null, out DuckWhite);
            UpperArm = Part(name, "upper_arm", rig.upperArm, drawn ? Figures.PlayerUpperArm : (Func<Drawing>)null, out _);
            Forearm = Part(name, "forearm", rig.forearm, drawn ? Figures.PlayerForearm : (Func<Drawing>)null, out _);
            Gun = Part(name, "gun", rig.gun, drawn ? Figures.PlayerGun : (Func<Drawing>)null, out _);
            Magazine = Part(name, "magazine", rig.magazine, drawn ? Figures.PlayerMagazine : (Func<Drawing>)null, out _);
            if (Duck == null)
            {
                Duck = Peek;
                DuckWhite = PeekWhite;
            }
        }

        /// <summary>找不到這個角色就改用預設角色。</summary>
        public static CharacterSkin Load(string name)
        {
            TextAsset json = Resources.Load<TextAsset>(Path(name, "character"));
            if (json == null || (name != Default && Resources.Load<Texture2D>(Path(name, "peek")) == null))
            {
                // 這行只會出現在瀏覽器的主控台，用英文才不必把字加進遊戲字型
                Debug.LogWarning("Character '" + name + "' not found, using " + Default);
                name = Default;
                json = Resources.Load<TextAsset>(Path(name, "character"));
            }
            return new CharacterSkin(name, JsonUtility.FromJson<CharacterRig>(json.text));
        }

        private static string Path(string name, string file) => "Characters/" + name + "/" + file;

        private static Sprite Part(string name, string file, PartRig rig, Func<Drawing> builtIn, out Sprite white)
        {
            white = null;
            Texture2D texture = Resources.Load<Texture2D>(Path(name, file));
            if (texture == null)
            {
                if (builtIn == null)
                    return null;
                white = ShapeFactory.FigureWhite("player/" + file, builtIn, 128f);
                return ShapeFactory.Figure("player/" + file, builtIn, 128f);
            }

            float pixelsPerUnit = texture.height / Mathf.Max(0.01f, rig.height);
            var pivot = new Vector2(rig.pivotX, rig.pivotY);
            white = ToSprite(Whitened(texture), pivot, pixelsPerUnit);
            return ToSprite(texture, pivot, pixelsPerUnit);
        }

        private static Sprite ToSprite(Texture2D texture, Vector2 pivot, float pixelsPerUnit) =>
            texture == null ? null : Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero);

        /// <summary>同樣輪廓的全白圖，受擊時閃一下用。圖片讀不到像素就不閃。</summary>
        private static Texture2D Whitened(Texture2D source)
        {
            if (!source.isReadable)
                return null;
            Color32[] pixels = source.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, pixels[i].a);
            var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
