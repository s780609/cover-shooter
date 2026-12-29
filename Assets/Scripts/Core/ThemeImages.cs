using System.Collections.Generic;

namespace CoverShooter.Core
{
    /// <summary>一張可以用 PNG 換掉的圖：檔名、在遊戲裡的高度（遊戲單位）、對位點（0 到 1，從左下角算）。</summary>
    public sealed class ThemeImage
    {
        public readonly string Name;
        public readonly float Height, PivotX, PivotY;

        public ThemeImage(string name, float height, float pivotX = 0.5f, float pivotY = 0.5f)
        {
            Name = name;
            Height = height;
            PivotX = pivotX;
            PivotY = pivotY;
        }
    }

    /// <summary>
    /// 主角以外可以抽換的圖。PNG 放在 Assets/StreamingAssets/Themes/casino，檔名是 Name 加上 .png；
    /// 沒放的就用程式畫的圖。每張圖該畫什麼、多大，寫在 docs/assets.md。
    /// </summary>
    public static class ThemeImages
    {
        public const string Folder = "Themes/casino";

        public static readonly ThemeImage Background = new ThemeImage("background", 9f);
        public static readonly ThemeImage BackgroundPortrait = new ThemeImage("background_portrait", 16f);

        // 敵人：命中判定以圖的正中心為圓心
        public static readonly ThemeImage Rusher = new ThemeImage("rusher", 1.9f);
        public static readonly ThemeImage Rifleman = new ThemeImage("rifleman", 2.3f);
        public static readonly ThemeImage Shield = new ThemeImage("shield", 2f);
        public static readonly ThemeImage ShieldPlate = new ThemeImage("shield_plate", 1.9f);
        /// <summary>對位點在弱點下方 1 單位，和 balance.json 的 weakPointOffsetY 配合。</summary>
        public static readonly ThemeImage Boss = new ThemeImage("boss", 5.1f, 0.5f, 2.35f / 5.1f);
        public static readonly ThemeImage BossShutter = new ThemeImage("boss_shutter", 1.5f);
        public static readonly ThemeImage BossReels = new ThemeImage("boss_reels", 1.5f);
        public static readonly ThemeImage BossJackpot = new ThemeImage("boss_777", 1.5f);

        /// <summary>高度 2：牌本身只佔圖的一半左右，四周是光暈。</summary>
        public static readonly ThemeImage Shot = new ThemeImage("shot", 2f);
        public static readonly ThemeImage ShotUltimate = new ThemeImage("shot_ultimate", 2f);
        public static readonly ThemeImage Coin = new ThemeImage("coin", 0.4f);

        public static readonly ThemeImage CardBack = new ThemeImage("card_back", 4.8f);
        public static readonly ThemeImage CardFront = new ThemeImage("card_front", 4.8f);

        private static readonly ThemeImage[] Covers =
        {
            new ThemeImage("cover_0", 2f, 0.5f, 0f), new ThemeImage("cover_1", 2f, 0.5f, 0f),
            new ThemeImage("cover_2", 2f, 0.5f, 0f), new ThemeImage("cover_3", 2f, 0.5f, 0f),
        };

        private static readonly Dictionary<string, ThemeImage> Icons = new Dictionary<string, ThemeImage>();

        /// <summary>掩體：0 完整、1 受損、2 殘破、3 全毀。底邊中央貼地。</summary>
        public static ThemeImage Cover(int stage) => Covers[stage];

        /// <summary>強化卡的圖示，檔名是 icon_ 加上強化的 Id。</summary>
        public static ThemeImage Icon(string upgradeId)
        {
            if (!Icons.TryGetValue(upgradeId, out ThemeImage image))
                Icons[upgradeId] = image = new ThemeImage("icon_" + upgradeId, 1.9f);
            return image;
        }

        public static IEnumerable<ThemeImage> All
        {
            get
            {
                yield return Background;
                yield return BackgroundPortrait;
                foreach (ThemeImage cover in Covers)
                    yield return cover;
                yield return Rusher;
                yield return Rifleman;
                yield return Shield;
                yield return ShieldPlate;
                yield return Boss;
                yield return BossShutter;
                yield return BossReels;
                yield return BossJackpot;
                yield return Shot;
                yield return ShotUltimate;
                yield return Coin;
                yield return CardBack;
                yield return CardFront;
                foreach (string id in Upgrades.Ids)
                    yield return Icon(id);
            }
        }
    }
}
