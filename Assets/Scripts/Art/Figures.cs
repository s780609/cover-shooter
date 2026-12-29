namespace CoverShooter.Art
{
    /// <summary>
    /// 所有角色造型。題材是「失控的工地機械」：敵人都是機器，玩家是兔耳西裝的保全。
    /// 會動的部分（槍、盾牌、Boss 裝甲）分開畫，由畫面層各自擺放。
    /// </summary>
    public static class Figures
    {
        private static readonly Rgb Steel = Rgb.Hex(0x5b6580);
        private static readonly Rgb DarkSteel = Rgb.Hex(0x343b52);
        private static readonly Rgb Black = Rgb.Hex(0x1a1e2e);
        private static readonly Rgb White = Rgb.Hex(0xf2f4f8);
        private static readonly Rgb Glow = Rgb.Hex(0xff4d5e);
        private static readonly Rgb GlowHot = Rgb.Hex(0xffc9a8);

        private static readonly Rgb Coral = Rgb.Hex(0xf0603f);
        private static readonly Rgb Violet = Rgb.Hex(0x8f6bea);
        private static readonly Rgb Amber = Rgb.Hex(0xf2b233);
        private static readonly Rgb Teal = Rgb.Hex(0x1fa7a0);
        private static readonly Rgb Skin = Rgb.Hex(0xe2a57e);
        private static readonly Rgb Suit = Rgb.Hex(0x343850);
        private static readonly Rgb SuitSeam = Rgb.Hex(0x171a29);
        private static readonly Rgb Trousers = Rgb.Hex(0x454a66);
        private static readonly Rgb Hair = Rgb.Hex(0xf0c878);
        private static readonly Rgb HairDark = Rgb.Hex(0xb98440);
        private static readonly Rgb Leaf = Rgb.Hex(0x4fc05a);
        private static readonly Rgb Gold = Rgb.Hex(0xf2c14e);
        private static readonly Rgb Red = Rgb.Hex(0xe0404a);
        private static readonly Rgb Wood = Rgb.Hex(0x9a5a34);
        private static readonly Rgb SuitFar = Rgb.Hex(0x262a3d);
        private static readonly Rgb Concrete = Rgb.Hex(0xb4bac6);

        /// <summary>衝鋒兵：矮胖的履帶機，兩支鑽頭手臂。</summary>
        public static Drawing Rusher() => new Drawing(-1.05f, -0.95f, 1.05f, 0.95f)
            .Mirror((d, s) => d
                // 履帶
                .Box(s * 0.36f, -0.58f, 0.36f, 0.4f, 0.13f, Black)
                .Box(s * 0.36f, -0.5f, 0.24f, 0.07f, 0.02f, Steel)
                .Box(s * 0.36f, -0.64f, 0.24f, 0.07f, 0.02f, Steel)
                // 手臂與鑽頭
                .Line(s * 0.44f, 0f, s * 0.72f, 0.02f, 0.18f, DarkSteel)
                .Poly(Rgb.Hex(0xd5dbe8), 0.02f, false, s * 0.58f, 0.08f, s * 0.9f, 0.08f, s * 0.74f, 0.7f)
                .Line(s * 0.63f, 0.22f, s * 0.84f, 0.3f, 0.035f, Steel, true)
                .Line(s * 0.67f, 0.4f, s * 0.8f, 0.46f, 0.035f, Steel, true)
                .Box(s * 0.74f, 0.06f, 0.4f, 0.16f, 0.05f, Coral))
            // 身體
            .Box(0f, 0f, 1f, 0.86f, 0.24f, Coral)
            .Box(0f, -0.27f, 0.62f, 0.13f, 0.04f, DarkSteel)
            .Box(-0.18f, -0.27f, 0.05f, 0.13f, 0f, Black, 0f, true)
            .Box(0f, -0.27f, 0.05f, 0.13f, 0f, Black, 0f, true)
            .Box(0.18f, -0.27f, 0.05f, 0.13f, 0f, Black, 0f, true)
            // 面罩與生氣的眼睛
            .Box(0f, 0.09f, 0.76f, 0.34f, 0.13f, Black)
            .Mirror((d, s) => d
                .Poly(Glow, 0.02f, true, s * 0.07f, 0.03f, s * 0.29f, 0.03f, s * 0.29f, 0.19f, s * 0.07f, 0.09f)
                .Circle(s * 0.2f, 0.08f, 0.03f, GlowHot, true))
            // 警示燈
            .Box(0f, 0.47f, 0.26f, 0.08f, 0.02f, DarkSteel)
            .Box(0f, 0.57f, 0.17f, 0.18f, 0.08f, Glow);

        /// <summary>槍兵：細長三腳架，一顆大鏡頭，肩上長槍。</summary>
        public static Drawing Rifleman() => new Drawing(-0.95f, -1.05f, 0.95f, 1.3f)
            // 三腳
            .Line(0f, -0.25f, 0f, -0.88f, 0.09f, DarkSteel)
            .Mirror((d, s) => d
                .Line(s * 0.1f, -0.2f, s * 0.42f, -0.5f, 0.11f, Steel)
                .Line(s * 0.42f, -0.5f, s * 0.46f, -0.9f, 0.08f, DarkSteel)
                .Circle(s * 0.42f, -0.5f, 0.08f, Violet)
                .Box(s * 0.47f, -0.93f, 0.22f, 0.08f, 0.03f, Black))
            // 身體
            .Poly(Violet, 0.07f, false, -0.23f, 0.22f, 0.23f, 0.22f, 0.13f, -0.24f, -0.13f, -0.24f)
            .Box(0f, 0.04f, 0.2f, 0.06f, 0.02f, Black, 0f, true)
            .Box(0f, -0.07f, 0.16f, 0.06f, 0.02f, Black, 0f, true)
            // 頭：鏡頭
            .Box(0f, 0.33f, 0.14f, 0.16f, 0.02f, DarkSteel)
            .Box(0f, 0.63f, 0.62f, 0.5f, 0.17f, Violet)
            .Circle(0f, 0.62f, 0.2f, Black)
            .Circle(0f, 0.62f, 0.13f, Glow, true)
            .Circle(0.04f, 0.67f, 0.045f, GlowHot, true)
            .Line(-0.2f, 0.88f, -0.28f, 1.12f, 0.035f, Steel)
            .Circle(-0.28f, 1.14f, 0.05f, Glow, true)
            // 長槍，槍口朝玩家
            .Line(0.2f, 0.14f, 0.44f, 0.02f, 0.12f, Steel)
            .Box(0.52f, 0.18f, 0.2f, 0.78f, 0.05f, DarkSteel)
            .Box(0.52f, 0.36f, 0.26f, 0.2f, 0.05f, Violet)
            .Box(0.52f, -0.36f, 0.11f, 0.42f, 0.03f, Steel)
            .Box(0.52f, -0.58f, 0.18f, 0.12f, 0.03f, Black)
            .Circle(0.52f, 0.66f, 0.07f, Glow, true);

        /// <summary>盾兵的身體；盾牌另外畫。</summary>
        public static Drawing ShieldBody() => new Drawing(-1.05f, -1f, 1.05f, 1f)
            .Mirror((d, s) => d
                .Box(s * 0.3f, -0.62f, 0.32f, 0.44f, 0.08f, DarkSteel)
                .Box(s * 0.32f, -0.84f, 0.42f, 0.16f, 0.06f, Black)
                .Line(s * 0.6f, 0.2f, s * 0.78f, -0.2f, 0.24f, DarkSteel)
                .Circle(s * 0.8f, -0.26f, 0.16f, Steel)
                .Circle(s * 0.6f, 0.24f, 0.25f, Amber))
            .Box(0f, 0.02f, 1.12f, 0.92f, 0.2f, Amber)
            // 露出的動力核心：打這裡才有效
            .Box(0f, -0.08f, 0.56f, 0.46f, 0.1f, Black)
            .Circle(0f, -0.08f, 0.16f, Glow, true)
            .Circle(0f, -0.08f, 0.08f, GlowHot, true)
            // 頭
            .Box(0f, 0.6f, 0.56f, 0.38f, 0.12f, DarkSteel)
            .Box(0f, 0.8f, 0.68f, 0.13f, 0.06f, Amber)
            .Box(0f, 0.58f, 0.4f, 0.09f, 0.03f, Glow, 0f, true);

        /// <summary>盾牌：一整塊道路警示牌。</summary>
        public static Drawing ShieldPlate() => new Drawing(-0.95f, -0.95f, 0.95f, 0.95f)
            .Poly(Steel, 0.06f, false, -0.6f, 0.72f, 0.6f, 0.72f, 0.78f, 0.4f, 0.7f, -0.42f, 0f, -0.78f, -0.7f, -0.42f, -0.78f, 0.4f)
            .Poly(White, 0.02f, false, -0.52f, 0.62f, 0.52f, 0.62f, 0.67f, 0.36f, 0.6f, -0.34f, 0f, -0.65f, -0.6f, -0.34f, -0.67f, 0.36f)
            .Poly(Coral, 0f, false, -0.63f, 0.18f, 0f, 0.5f, 0.63f, 0.18f, 0.62f, -0.06f, 0f, 0.26f, -0.62f, -0.06f)
            .Poly(Coral, 0f, false, -0.6f, -0.26f, 0f, 0.06f, 0.6f, -0.26f, 0.57f, -0.35f, 0.38f, -0.44f, 0f, -0.18f, -0.38f, -0.44f, -0.57f, -0.35f)
            .Mirror((d, s) => d
                .Circle(s * 0.5f, 0.54f, 0.045f, DarkSteel)
                .Circle(s * 0.12f, -0.52f, 0.045f, DarkSteel));

        /// <summary>Boss 的身體；弱點在 (0, 1)，和 balance.json 的 weakPointOffset 一致。</summary>
        public static Drawing BossBody() => new Drawing(-3f, -2.35f, 3f, 2.75f)
            // 履帶底盤
            .Mirror((d, s) => d
                .Box(s * 1f, -1.72f, 1.15f, 0.95f, 0.36f, Black)
                .Circle(s * 0.7f, -1.72f, 0.24f, Steel)
                .Circle(s * 1.3f, -1.72f, 0.24f, Steel)
                .Circle(s * 0.7f, -1.72f, 0.09f, Black)
                .Circle(s * 1.3f, -1.72f, 0.09f, Black))
            .Box(0f, -1.3f, 1.9f, 0.5f, 0.12f, DarkSteel)
            // 煙囪
            .Mirror((d, s) => d
                .Box(s * 1.02f, 2.02f, 0.3f, 1f, 0.06f, DarkSteel)
                .Box(s * 1.02f, 2.5f, 0.42f, 0.16f, 0.05f, Steel))
            // 左臂：機砲
            .Line(-1.5f, 0.75f, -2.2f, -0.05f, 0.42f, DarkSteel)
            .Box(-2.25f, -0.55f, 0.82f, 1.05f, 0.18f, Steel)
            .Box(-2.45f, -1.3f, 0.2f, 0.7f, 0.05f, DarkSteel)
            .Box(-2.05f, -1.3f, 0.2f, 0.7f, 0.05f, DarkSteel)
            .Box(-2.25f, -1.62f, 0.72f, 0.16f, 0.05f, Black)
            .Circle(-2.25f, -0.5f, 0.17f, Glow, true)
            // 右臂：挖土機爪
            .Line(1.5f, 0.75f, 2.25f, 0.05f, 0.42f, DarkSteel)
            .Circle(2.28f, -0.02f, 0.3f, Steel)
            .Poly(Amber, 0.06f, false, 1.75f, -0.3f, 2.8f, -0.3f, 2.72f, -0.95f, 2.2f, -1.2f, 1.75f, -0.95f)
            .Poly(White, 0.02f, false, 1.76f, -0.98f, 1.98f, -1.08f, 1.8f, -1.5f)
            .Poly(White, 0.02f, false, 2.1f, -1.15f, 2.34f, -1.13f, 2.2f, -1.62f)
            .Poly(White, 0.02f, false, 2.48f, -1.06f, 2.7f, -0.94f, 2.62f, -1.46f)
            // 軀幹
            .Poly(Rgb.Hex(0xc9423f), 0.14f, false, -1.5f, 1.35f, -0.85f, 1.85f, 0.85f, 1.85f, 1.5f, 1.35f, 1.2f, -0.95f, -1.2f, -0.95f)
            // 肩甲與警示條紋
            .Mirror((d, s) => d
                .Box(s * 1.5f, 1.05f, 0.95f, 0.72f, 0.2f, Amber, s * -14f)
                .Line(s * 1.28f, 0.86f, s * 1.46f, 1.32f, 0.12f, Black, true)
                .Line(s * 1.56f, 0.8f, s * 1.74f, 1.26f, 0.12f, Black, true))
            // 臉：在核心下方，咧嘴的格柵
            .Box(0f, -0.24f, 1.7f, 0.95f, 0.2f, Black)
            .Mirror((d, s) => d
                .Poly(Glow, 0.03f, true, s * 0.18f, -0.08f, s * 0.68f, -0.02f, s * 0.66f, 0.14f, s * 0.2f, 0f)
                .Circle(s * 0.46f, 0.01f, 0.045f, GlowHot, true)
                .Box(s * 0.13f, -0.42f, 0.17f, 0.26f, 0.03f, Steel)
                .Box(s * 0.37f, -0.4f, 0.17f, 0.24f, 0.03f, Steel)
                .Box(s * 0.6f, -0.36f, 0.15f, 0.2f, 0.03f, Steel))
            // 核心艙
            .Circle(0f, 1f, 0.74f, DarkSteel)
            .Circle(0f, 1f, 0.6f, Black);

        /// <summary>平時蓋住弱點的裝甲。</summary>
        public static Drawing BossArmor() => new Drawing(-0.75f, -0.75f, 0.75f, 0.75f)
            .Circle(0f, 0f, 0.6f, Steel)
            .Line(-0.5f, 0f, 0.5f, 0f, 0.05f, Black, true)
            .Line(0f, -0.5f, 0f, 0.5f, 0.05f, Black, true)
            .Circle(0f, 0f, 0.2f, DarkSteel)
            .Mirror((d, s) => d
                .Circle(s * 0.33f, 0.33f, 0.05f, Black, true)
                .Circle(s * 0.33f, -0.33f, 0.05f, Black, true));

        /// <summary>蓄力時露出的核心。</summary>
        public static Drawing BossCore() => new Drawing(-0.75f, -0.75f, 0.75f, 0.75f)
            .Circle(0f, 0f, 0.56f, Rgb.Hex(0xb31f4a), true)
            .Circle(0f, 0f, 0.43f, Glow, true)
            .Circle(0f, 0f, 0.28f, Rgb.Hex(0xffa04d), true)
            .Circle(0f, 0f, 0.15f, Rgb.Hex(0xfff3c4), true);

        /// <summary>玩家探頭：從背後看，站直。槍另外畫，接在 (0.42, 0.62)。</summary>
        public static Drawing PlayerPeeking() => new Drawing(-0.95f, -1.35f, 0.95f, 2.2f)
            // 長褲與短靴
            .Mirror((d, s) => d
                .Line(s * 0.17f, -0.3f, s * 0.23f, -1f, 0.27f, Trousers)
                .Box(s * 0.25f, -1.14f, 0.32f, 0.22f, 0.08f, Black))
            // 手臂
            .Line(-0.34f, 0.5f, -0.52f, 0.14f, 0.21f, Suit)
            .Line(-0.52f, 0.14f, -0.2f, 0.26f, 0.18f, Suit)
            .Line(0.34f, 0.5f, 0.46f, 0.49f, 0.22f, Suit)
            .PlayerUpperBody(0f);

        /// <summary>
        /// 玩家縮回：側身蹲著，面向右邊。靠近鏡頭的手臂、槍和彈匣另外畫，換彈時會動。
        /// 遠側的手握在槍的握把 (0.27, -0.13)。
        /// </summary>
        public static Drawing PlayerDucking() => new Drawing(-0.95f, -1.35f, 0.95f, 1.75f)
            // 遠側的兔耳和手臂
            .Poly(SuitFar, 0.06f, false, 0.1f, 0.84f, 0.3f, 1.2f, 0.56f, 1.3f, 0.6f, 1.16f, 0.4f, 1.04f, 0.24f, 0.8f)
            .Line(0.12f, 0.06f, 0.2f, -0.16f, 0.19f, SuitFar)
            .Line(0.2f, -0.16f, 0.27f, -0.13f, 0.17f, SuitFar)
            // 後腳跪地
            .Line(-0.04f, -0.56f, -0.1f, -1.04f, 0.26f, Trousers)
            .Line(-0.1f, -1.1f, -0.52f, -1.12f, 0.2f, Trousers)
            .Box(-0.62f, -1.08f, 0.2f, 0.3f, 0.07f, Black)
            // 前腳踩地
            .Line(-0.02f, -0.54f, 0.42f, -0.5f, 0.27f, Trousers)
            .Line(0.42f, -0.5f, 0.4f, -1.02f, 0.22f, Trousers)
            .Box(0.47f, -1.15f, 0.38f, 0.2f, 0.08f, Black)
            // 外套
            .Poly(Suit, 0.07f, false, -0.2f, 0.1f, 0.02f, 0.18f, 0.2f, 0.08f, 0.24f, -0.14f, 0.16f, -0.36f, 0.24f, -0.62f, -0.22f, -0.62f, -0.18f, -0.3f)
            .Box(0.02f, -0.36f, 0.4f, 0.07f, 0.03f, SuitSeam, 0f, true)
            .Circle(0.14f, -0.36f, 0.04f, Gold, true)
            // 脖子、襯衫領
            .Box(0.06f, 0.26f, 0.17f, 0.16f, 0.05f, Skin)
            .Box(0.05f, 0.19f, 0.3f, 0.1f, 0.04f, White)
            // 頭：後腦的頭髮、臉、瀏海、盤髮
            .Circle(0.02f, 0.58f, 0.34f, Hair)
            .Circle(0.14f, 0.5f, 0.26f, Skin)
            .Poly(Hair, 0.05f, false, -0.12f, 0.82f, 0.22f, 0.84f, 0.4f, 0.66f, 0.34f, 0.58f, 0.14f, 0.66f, -0.02f, 0.56f, -0.1f, 0.3f, -0.18f, 0.36f)
            .Circle(-0.27f, 0.42f, 0.18f, Hair)
            .Line(-0.36f, 0.4f, -0.2f, 0.5f, 0.03f, HairDark, true)
            .Line(-0.32f, 0.32f, -0.16f, 0.42f, 0.03f, HairDark, true)
            .Line(0.02f, 0.82f, -0.06f, 0.64f, 0.025f, HairDark, true)
            .Line(0.2f, 0.8f, 0.18f, 0.68f, 0.025f, HairDark, true)
            // 眼睛、腮紅
            .Box(0.3f, 0.5f, 0.055f, 0.11f, 0.027f, Rgb.Hex(0x2f7a45), 0f, true)
            .Circle(0.24f, 0.39f, 0.045f, Rgb.Hex(0xf0a08a), true)
            // 髮箍、近側的兔耳、四葉草、耳飾
            .Line(0f, 0.56f, 0.04f, 0.92f, 0.07f, Suit)
            .Poly(Suit, 0.06f, false, -0.04f, 0.88f, -0.2f, 1.3f, -0.14f, 1.6f, 0f, 1.34f, 0.1f, 0.9f)
            .Clover(-0.02f, 0.62f)
            .Line(-0.02f, 0.5f, -0.03f, 0.3f, 0.03f, Red, true)
            .Circle(-0.03f, 0.28f, 0.035f, Red, true);

        /// <summary>靠近鏡頭的上臂，原點在肩膀，朝下，長 0.4。</summary>
        public static Drawing PlayerUpperArm() => new Drawing(-0.2f, -0.6f, 0.2f, 0.2f)
            .Line(0f, 0f, 0f, -0.4f, 0.21f, Suit);

        /// <summary>前臂和手，原點在手肘，朝下，手心在 0.42。</summary>
        public static Drawing PlayerForearm() => new Drawing(-0.2f, -0.62f, 0.2f, 0.2f)
            .Line(0f, 0f, 0f, -0.28f, 0.19f, Suit)
            .Box(0f, -0.32f, 0.22f, 0.08f, 0.03f, White)
            .Circle(0f, -0.42f, 0.11f, White);

        /// <summary>彈匣，原點在中心，插進槍的那一端朝上。</summary>
        public static Drawing PlayerMagazine() => new Drawing(-0.16f, -0.28f, 0.16f, 0.28f)
            .Box(0f, 0f, 0.15f, 0.36f, 0.03f, Rgb.Hex(0x8f9bb8))
            .Box(0f, -0.14f, 0.15f, 0.08f, 0.02f, DarkSteel, 0f, true)
            .Box(0f, 0.13f, 0.09f, 0.05f, 0.01f, Gold, 0f, true);

        /// <summary>玩家的槍，原點在握把，槍口朝上。彈匣另外畫，接在 (0.2, 0.12)。</summary>
        public static Drawing PlayerGun() => new Drawing(-0.35f, -0.5f, 0.35f, 1.25f)
            .Box(0f, -0.24f, 0.17f, 0.36f, 0.05f, Wood)
            .Box(0f, 0.12f, 0.22f, 0.46f, 0.05f, DarkSteel)
            .Box(0f, 0.5f, 0.2f, 0.42f, 0.05f, Wood)
            .Box(0f, 0.78f, 0.09f, 0.3f, 0.02f, Steel)
            .Box(0f, 1f, 0.15f, 0.34f, 0.04f, Black)
            .Mirror((d, s) => d.Box(s * 0.045f, 0.5f, 0.025f, 0.3f, 0.01f, Rgb.Hex(0x5e3520), 0f, true))
            .Circle(0f, -0.04f, 0.12f, White);

        /// <summary>槍口火光：往上噴，原點在槍口。角色沒有自己的 muzzle_flash.png 時用這張。</summary>
        public static Drawing MuzzleFlash() => new Drawing(-0.7f, -0.3f, 0.7f, 1.4f, 0f)
            .Poly(Gold, 0.02f, true, 0f, 0f, -0.2f, 0.3f, -0.07f, 0.28f, -0.3f, 0.62f, -0.05f, 0.5f, 0f, 1f, 0.05f, 0.5f, 0.3f, 0.62f, 0.07f, 0.28f, 0.2f, 0.3f)
            .Glow(0.25f, 0.5f)
            .Poly(Rgb.Hex(0xfff1c9), 0.02f, true, 0f, 0.04f, -0.08f, 0.26f, 0f, 0.7f, 0.08f, 0.26f);

        /// <summary>彈殼。角色沒有自己的 shell.png 時用這張。</summary>
        public static Drawing Shell() => new Drawing(-0.1f, -0.14f, 0.1f, 0.14f, 0f)
            .Box(0f, 0f, 0.08f, 0.2f, 0.025f, Gold, 0f, true)
            .Box(0f, -0.08f, 0.1f, 0.04f, 0.01f, Rgb.Hex(0xb8862b), 0f, true);

        /// <summary>金幣，打斷 Boss 時灑出來。沒有 coin.png 時用這張。</summary>
        public static Drawing Coin() => new Drawing(-0.2f, -0.2f, 0.2f, 0.2f, 0f)
            .Circle(0f, 0f, 0.17f, Rgb.Hex(0xb8862b), true)
            .Circle(0f, 0f, 0.135f, Gold, true)
            .Box(-0.04f, 0.04f, 0.045f, 0.12f, 0.02f, Rgb.Hex(0xfff1c9), -25f, true);

        /// <summary>強化牌的牌背：黑底、酒紅菱格、金邊。沒有 card_back.png 時用這張。</summary>
        public static Drawing CardBack()
        {
            Rgb ink = Rgb.Hex(0x120c12), wine = Rgb.Hex(0x7a1430);
            var d = new Drawing(-2.05f, -2.4f, 2.05f, 2.4f, 0f);
            d.Box(0f, 0f, 4f, 4.7f, 0.26f, Gold, 0f, true)
                .Box(0f, 0f, 3.88f, 4.58f, 0.22f, ink, 0f, true)
                .Box(0f, 0f, 3.46f, 4.16f, 0.1f, wine, 0f, true)
                .Box(0f, 0f, 3.38f, 4.08f, 0.08f, ink, 0f, true);
            for (int row = -3; row <= 3; row++)
                for (int column = -2; column <= 2; column++)
                    if ((row + column) % 2 == 0)
                        d.Box(column * 0.66f, row * 0.56f, 0.34f, 0.34f, 0.02f, wine, 45f, true);
            return d.Circle(0f, 0f, 0.62f, ink, true)
                .Ring(0f, 0f, 0.56f, 0.05f, Gold, true)
                .Box(0f, 0f, 0.42f, 0.42f, 0.03f, Gold, 45f, true);
        }

        /// <summary>Boss 大招放出來那一刻轉輪上的 777。沒有 boss_777.png 時用這張。</summary>
        public static Drawing Jackpot()
        {
            var d = new Drawing(-0.75f, -0.75f, 0.75f, 0.75f, 0f);
            d.Box(0f, 0f, 1.4f, 1.1f, 0.1f, Rgb.Hex(0x7a1430), 0f, true)
                .Box(0f, 0f, 1.3f, 1f, 0.08f, Rgb.Hex(0x120c12), 0f, true);
            foreach (float x in new[] { -0.42f, 0f, 0.42f })
                d.Line(x - 0.14f, 0.3f, x + 0.14f, 0.3f, 0.1f, Gold, true)
                    .Line(x + 0.14f, 0.3f, x - 0.05f, -0.32f, 0.1f, Gold, true);
            return d;
        }

        /// <summary>掩體：0 完整、1 龜裂、2 殘破、3 全毀。</summary>
        public static Drawing Cover(int stage)
        {
            var d = new Drawing(-2.9f, -0.8f, 2.9f, 0.85f);
            if (stage >= 3)
            {
                return d
                    .Poly(Concrete.Shade(-0.15f), 0.05f, false, -2.5f, -0.6f, -2.2f, -0.2f, -1.6f, -0.3f, -1.3f, -0.6f)
                    .Poly(Concrete.Shade(-0.1f), 0.05f, false, -1f, -0.6f, -0.7f, -0.36f, -0.3f, -0.42f, -0.1f, -0.6f)
                    .Poly(Concrete.Shade(-0.15f), 0.05f, false, 0.5f, -0.6f, 0.8f, -0.32f, 1.2f, -0.4f, 1.4f, -0.6f)
                    .Poly(Concrete, 0.05f, false, 1.6f, -0.6f, 1.8f, -0.1f, 2.3f, -0.25f, 2.55f, -0.6f)
                    .Line(-1.8f, -0.3f, -1.5f, 0.15f, 0.05f, Steel)
                    .Line(2f, -0.2f, 1.8f, 0.3f, 0.05f, Steel);
            }

            float[] body = stage == 2
                ? new[] { -2.65f, -0.62f, -2.5f, 0.2f, -2.2f, 0.05f, -1.9f, 0.5f, -1.2f, 0.55f, -0.9f, 0.1f, -0.4f, 0.22f, 0f, -0.05f, 0.5f, 0.3f, 1.1f, 0.6f, 1.7f, 0.5f, 1.9f, 0f, 2.3f, 0.15f, 2.65f, -0.62f }
                : stage == 1
                    ? new[] { -2.65f, -0.62f, -2.45f, 0.62f, -1.5f, 0.65f, -1.3f, 0.42f, -1f, 0.65f, 0.9f, 0.65f, 1.15f, 0.35f, 1.5f, 0.62f, 2.45f, 0.62f, 2.65f, -0.62f }
                    : new[] { -2.65f, -0.62f, -2.45f, 0.65f, 2.45f, 0.65f, 2.65f, -0.62f };
            d.Poly(Concrete, 0.06f, false, body);

            // 紅白警示條，破損越多剩越少
            Rgb red = Rgb.Hex(0xe0483e);
            for (int i = 0; i < 9; i++)
            {
                if (stage == 2 && (i == 0 || i == 3 || i == 4 || i == 8))
                    continue;
                float x = -2.12f + i * 0.53f;
                d.Poly(i % 2 == 0 ? red : White, 0f, false, x - 0.33f, -0.18f, x + 0.2f, -0.18f, x + 0.33f, 0.14f, x - 0.2f, 0.14f);
            }
            d.Box(0f, -0.52f, 5f, 0.12f, 0.04f, Concrete.Shade(-0.3f));

            if (stage >= 1)
            {
                Rgb crack = Rgb.Hex(0x3a4052);
                Crack(d, crack, -1.3f, 0.42f, -1.42f, 0.18f, -1.22f, -0.04f, -1.4f, -0.34f);
                Crack(d, crack, 1.15f, 0.35f, 1.02f, 0.1f, 1.25f, -0.12f, 1.12f, -0.4f);
                Crack(d, crack, 0.1f, stage == 1 ? 0.65f : -0.05f, 0.2f, -0.12f, 0.02f, -0.3f, 0.12f, -0.5f);
                if (stage == 2)
                {
                    Crack(d, crack, -1.9f, 0.5f, -2f, 0.1f, -1.8f, -0.2f, -1.95f, -0.5f);
                    Crack(d, crack, 1.7f, 0.5f, 1.75f, 0.05f, 1.6f, -0.25f, 1.8f, -0.5f);
                    d.Line(-0.4f, 0.2f, -0.3f, 0.55f, 0.05f, Steel).Line(0.1f, 0f, -0.05f, 0.4f, 0.05f, Steel);
                }
            }
            return d;
        }

        /// <summary>玩家上半身：黑西裝外套、金髮盤髮、兔耳、四葉草髮飾。y 是整體上下位移。</summary>
        private static Drawing PlayerUpperBody(this Drawing d, float y) => d
            // 兔耳：左耳直立，右耳折下來
            .Poly(Suit, 0.06f, false, -0.2f, 1.3f + y, -0.34f, 1.78f + y, -0.27f, 2.06f + y, -0.14f, 1.8f + y, -0.08f, 1.34f + y)
            .Poly(Suit, 0.06f, false, 0.08f, 1.34f + y, 0.16f, 1.74f + y, 0.3f, 1.8f + y, 0.32f, 1.62f + y, 0.2f, 1.3f + y)
            .Poly(Suit, 0.06f, false, 0.2f, 1.78f + y, 0.36f, 1.84f + y, 0.62f, 1.56f + y, 0.6f, 1.42f + y, 0.36f, 1.6f + y)
            // 外套：收腰、下襬分兩片
            .Poly(Suit, 0.06f, false, -0.34f, 0.6f + y, 0.34f, 0.6f + y, 0.27f, 0.12f + y, 0.36f, -0.34f + y, 0.04f, -0.3f + y, 0f, -0.1f + y, -0.04f, -0.3f + y, -0.36f, -0.34f + y, -0.27f, 0.12f + y)
            .Line(0f, 0.54f + y, 0f, -0.08f + y, 0.022f, SuitSeam, true)
            .Box(0f, 0.1f + y, 0.4f, 0.075f, 0.03f, SuitSeam, 0f, true)
            .Mirror((g, s) => g.Circle(s * 0.15f, 0.1f + y, 0.04f, Gold, true))
            // 脖子、白襯衫領
            .Box(0f, 0.74f + y, 0.2f, 0.18f, 0.05f, Skin)
            .Box(0f, 0.67f + y, 0.36f, 0.12f, 0.05f, White)
            // 頭髮：後腦、兩側髮絲、低盤髮
            .Mirror((g, s) => g.Line(s * 0.3f, 1.02f + y, s * 0.35f, 0.72f + y, 0.09f, Hair))
            .Circle(0f, 1.08f + y, 0.35f, Hair)
            .Circle(0f, 0.9f + y, 0.2f, Hair)
            .Line(-0.11f, 0.88f + y, 0.06f, 0.98f + y, 0.03f, HairDark, true)
            .Line(-0.07f, 0.8f + y, 0.11f, 0.9f + y, 0.03f, HairDark, true)
            .Line(-0.16f, 1.32f + y, -0.2f, 1.14f + y, 0.025f, HairDark, true)
            .Line(0.02f, 1.36f + y, 0.02f, 1.17f + y, 0.025f, HairDark, true)
            .Line(0.18f, 1.31f + y, 0.21f, 1.14f + y, 0.025f, HairDark, true)
            // 髮箍
            .Line(-0.27f, 1.29f + y, 0f, 1.41f + y, 0.07f, Suit)
            .Line(0f, 1.41f + y, 0.27f, 1.29f + y, 0.07f, Suit)
            // 四葉草髮飾、紅繩耳飾
            .Clover(-0.29f, 1.14f + y)
            .Line(0.37f, 0.94f + y, 0.38f, 0.7f + y, 0.03f, Red, true)
            .Circle(0.38f, 0.68f + y, 0.035f, Red, true);

        private static Drawing Clover(this Drawing d, float x, float y) => d
            .Circle(x - 0.06f, y - 0.06f, 0.07f, Leaf)
            .Circle(x + 0.06f, y - 0.06f, 0.07f, Leaf)
            .Circle(x - 0.06f, y + 0.06f, 0.07f, Leaf)
            .Circle(x + 0.06f, y + 0.06f, 0.07f, Leaf)
            .Circle(x, y, 0.03f, Gold, true);

        private static void Crack(Drawing d, Rgb color, params float[] p)
        {
            for (int i = 0; i + 3 < p.Length; i += 2)
                d.Line(p[i], p[i + 1], p[i + 2], p[i + 3], 0.05f - i * 0.005f, color, true);
        }
    }
}
