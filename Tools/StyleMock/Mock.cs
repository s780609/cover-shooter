using System;
using System.IO;
using CoverShooter.Art;

// 霓虹賭場風格確認圖用的造型：剪影加輪廓光，不畫細節
static class Mock
{
    static readonly Rgb Black = Rgb.Hex(0x0b0a10), Ink = Rgb.Hex(0x15121c), Wine = Rgb.Hex(0x7a1230), WineDark = Rgb.Hex(0x3a0a1c),
        Gold = Rgb.Hex(0xf2c14e), GoldDeep = Rgb.Hex(0xb8862b), Cyan = Rgb.Hex(0x4fe3ff), Cream = Rgb.Hex(0xfff1c9);
    const float LX = 0.3f, LY = 0.95f;      // 主光：前上方的霓虹

    static Drawing Lit(this Drawing d, float width = 0.06f) => d.Rim(Rgb.Hex(0x8a5a2a), width * 0.5f, 0f, 1f, 1f).Rim(Wine, width, -0.95f, 0.15f, 0.1f).Rim(Gold, width, LX, LY, 0.2f);

    // 主角探頭：背對鏡頭，兩腳站開，左手叉腰，右手另外畫。原點在兩腳中間的地面。
    public static Drawing Hero() => new Drawing(-1.2f, -0.05f, 1.2f, 3.6f, 0f)
        // 兔耳：左耳直立，右耳折下
        .Poly(Black, 0.07f, false, -0.2f, 2.66f, -0.36f, 3.36f, -0.22f, 3.44f, -0.06f, 2.72f)
        .Poly(Black, 0.07f, false, 0.08f, 2.7f, 0.22f, 3.1f, 0.36f, 3.12f, 0.24f, 2.7f)
        .Poly(Black, 0.06f, false, 0.22f, 3.1f, 0.36f, 3.14f, 0.7f, 2.84f, 0.62f, 2.72f)
        // 腿：站開，重心在右腳
        .Line(-0.15f, 1.4f, -0.3f, 0.8f, 0.27f, Black).Line(-0.3f, 0.8f, -0.44f, 0.2f, 0.2f, Black)
        .Line(0.15f, 1.4f, 0.2f, 0.8f, 0.27f, Black).Line(0.2f, 0.8f, 0.3f, 0.2f, 0.2f, Black)
        // 尖頭高跟短靴
        .Poly(Black, 0.03f, false, -0.56f, 0.3f, -0.34f, 0.3f, -0.36f, 0.02f, -0.66f, 0.02f)
        .Poly(Black, 0.03f, false, 0.2f, 0.3f, 0.42f, 0.3f, 0.52f, 0.02f, 0.22f, 0.02f)
        .Poly(Black, 0.05f, false, -0.3f, 1.52f, 0.3f, 1.52f, 0.27f, 1.24f, -0.27f, 1.24f)
        // 燕尾：兩片往外飄的尖尾
        .Poly(Ink, 0.03f, false, -0.3f, 1.72f, -0.02f, 1.72f, -0.26f, 1.2f, -0.7f, 0.8f, -0.44f, 1.3f)
        .Poly(Ink, 0.03f, false, 0.02f, 1.72f, 0.3f, 1.72f, 0.4f, 1.26f, 0.6f, 0.74f, 0.2f, 1.2f)
        // 短外套：肩寬、腰收
        .Poly(Ink, 0.07f, false, -0.44f, 2.3f, 0.44f, 2.3f, 0.24f, 1.68f, -0.24f, 1.68f)
        // 左手叉腰：上臂是外套，前臂是酒紅長手套
        .Line(-0.5f, 2.26f, -0.78f, 1.84f, 0.2f, Ink)
        .Line(-0.78f, 1.84f, -0.36f, 1.56f, 0.16f, Wine).Circle(-0.33f, 1.55f, 0.1f, Wine)
        // 頭和盤起來的頭髮
        .Circle(0f, 2.62f, 0.29f, WineDark).Circle(0.03f, 2.9f, 0.16f, WineDark)
        .Lit(0.07f)
        // 酒紅領結從脖子兩側露出來，直立那隻耳朵內側一道酒紅
        .Poly(Wine, 0.02f, true, -0.05f, 2.35f, -0.3f, 2.46f, -0.3f, 2.24f)
        .Poly(Wine, 0.02f, true, 0.05f, 2.35f, 0.3f, 2.46f, 0.3f, 2.24f)
        .Line(-0.2f, 2.84f, -0.27f, 3.24f, 0.05f, Wine, true)
        // 白領子、手套口的金邊、尾巴的小絨球
        .Line(-0.14f, 2.36f, 0.14f, 2.36f, 0.035f, Cream, true)
        .Line(-0.86f, 1.9f, -0.72f, 1.74f, 0.035f, Gold, true)
        .Circle(0f, 1.6f, 0.075f, Cream, true);

    // 瞄準用的上臂和前臂：垂直朝下畫，對位點在上端。前臂是酒紅長手套
    public static Drawing AimUpperArm() => new Drawing(-0.2f, -0.6f, 0.2f, 0.16f, 0f)
        .Line(0f, 0f, 0f, -0.45f, 0.2f, Ink).Lit(0.05f);
    public static Drawing AimForearm() => new Drawing(-0.2f, -0.66f, 0.2f, 0.16f, 0f)
        .Line(0f, 0f, 0f, -0.42f, 0.16f, Wine).Circle(0f, -0.47f, 0.1f, Wine).Lit(0.05f)
        .Line(-0.08f, -0.02f, 0.08f, -0.02f, 0.035f, Gold, true);

    // 金色衝鋒槍：槍口朝上，握把在原點，彈匣那一側朝右
    public static Drawing Smg() => new Drawing(-0.4f, -0.5f, 0.5f, 1.25f, 0f)
        .Box(0f, 0.28f, 0.2f, 0.86f, 0.05f, GoldDeep)              // 機匣
        .Box(0f, 0.9f, 0.09f, 0.5f, 0.03f, GoldDeep)                // 槍管
        .Box(0f, 1.08f, 0.14f, 0.16f, 0.04f, GoldDeep)              // 防火帽
        .Poly(GoldDeep, 0.03f, false, 0.06f, 0.1f, 0.22f, 0.02f, 0.16f, -0.22f, 0.02f, -0.12f)   // 握把
        .Poly(GoldDeep, 0.03f, false, -0.08f, -0.1f, 0.06f, -0.1f, 0.04f, -0.42f, -0.14f, -0.42f) // 槍托
        .Box(0.2f, 0.4f, 0.3f, 0.13f, 0.03f, GoldDeep, -8f)         // 彈匣
        .Rim(Cream, 0.05f, LX, LY).Rim(Gold, 0.06f, -0.9f, 0.3f)
        .Line(-0.02f, 0.02f, -0.02f, 0.6f, 0.025f, Black, true);

    public static Drawing MuzzleFlash() => new Drawing(-0.7f, -0.3f, 0.7f, 1.2f, 0f)
        .Poly(Gold, 0.02f, true, 0f, 0f, -0.2f, 0.3f, -0.07f, 0.28f, -0.3f, 0.62f, -0.05f, 0.5f, 0f, 1f, 0.05f, 0.5f, 0.3f, 0.62f, 0.07f, 0.28f, 0.2f, 0.3f).Glow(0.25f, 0.5f)
        .Poly(Cream, 0.02f, true, 0f, 0.04f, -0.08f, 0.26f, 0f, 0.7f, 0.08f, 0.26f);

    public static Drawing Shell() => new Drawing(-0.1f, -0.12f, 0.1f, 0.12f, 0f)
        .Box(0f, 0f, 0.07f, 0.16f, 0.025f, Gold).Rim(Cream, 0.03f, LX, LY);

    // 掩體：翻倒的賭桌，桌面朝向鏡頭這一側是背面，上緣露出綠絨改成酒紅絨
    public static Drawing Table() => new Drawing(-3.6f, -1.3f, 3.6f, 1.6f, 0f)
        .Line(-1.9f, 0.5f, -2.5f, 1.35f, 0.2f, Black).Line(1.9f, 0.5f, 2.5f, 1.35f, 0.2f, Black)      // 朝上的桌腳
        .Circle(-2.5f, 1.35f, 0.16f, Black).Circle(2.5f, 1.35f, 0.16f, Black)
        .Poly(Ink, 0.3f, false, -2.8f, -0.75f, 2.8f, -0.75f, 2.5f, 0.6f, 1.3f, 0.95f, -1.3f, 0.95f, -2.5f, 0.6f)
        .Rim(Rgb.Hex(0x8a5a2a), 0.04f, 0f, 1f, 1f).Rim(Wine, 0.08f, -1f, 0.1f, 0.1f).Rim(Gold, 0.09f, 0.2f, 1f, 0.25f)
        .Poly(WineDark, 0.2f, true, -2.5f, -0.55f, 2.5f, -0.55f, 2.25f, 0.45f, 1.15f, 0.72f, -1.15f, 0.72f, -2.25f, 0.45f)
        .Mirror((d, m) => d.Ring(m * 1.55f, 0f, 0.36f, 0.035f, GoldDeep, true)
            .Poly(GoldDeep, 0.01f, true, m * 1.55f, 0.22f, m * 1.55f + 0.14f, 0f, m * 1.55f, -0.22f, m * 1.55f - 0.14f, 0f));

    // 衝鋒兵：骰子機器人
    public static Drawing DiceBot() => new Drawing(-1f, -0.1f, 1f, 1.9f, 0f)
        .Line(-0.3f, 0.5f, -0.38f, 0.08f, 0.16f, Black).Line(0.3f, 0.5f, 0.38f, 0.08f, 0.16f, Black)
        .Line(-0.6f, 1.05f, -0.86f, 0.7f, 0.14f, Black).Line(0.6f, 1.05f, 0.86f, 0.7f, 0.14f, Black)
        .Box(0f, 1.05f, 1.1f, 1.1f, 0.2f, Ink, 6f)
        .Lit(0.06f)
        .Circle(-0.26f, 1.3f, 0.09f, Wine, true).Glow(0.12f, 0.5f).Circle(0f, 1.05f, 0.09f, Wine, true).Glow(0.12f, 0.5f).Circle(0.26f, 0.8f, 0.09f, Wine, true).Glow(0.12f, 0.5f);

    // 槍兵：發牌機器人，手上一疊牌
    public static Drawing Dealer() => new Drawing(-1f, -0.1f, 1f, 2.2f, 0f)
        .Poly(Ink, 0.1f, false, -0.34f, 0.1f, 0.34f, 0.1f, 0.46f, 1.3f, -0.46f, 1.3f)
        .Circle(0f, 1.66f, 0.3f, Black).Box(0f, 1.94f, 0.76f, 0.1f, 0.04f, Black)       // 頭和遮光帽簷
        .Line(0.44f, 1.2f, 0.74f, 0.86f, 0.14f, Black).Line(-0.44f, 1.2f, -0.7f, 0.9f, 0.14f, Black)
        .Lit(0.055f)
        .Box(0f, 1.66f, 0.4f, 0.07f, 0.03f, Wine, 0f, true).Glow(0.1f, 0.5f)
        .Poly(Wine, 0.01f, true, 0f, 1.22f, -0.12f, 1.3f, -0.12f, 1.14f).Poly(Wine, 0.01f, true, 0f, 1.22f, 0.12f, 1.3f, 0.12f, 1.14f)
        .Box(0.8f, 0.9f, 0.2f, 0.3f, 0.03f, Cream, -20f, true);

    // 盾兵：舉著大撲克牌當盾
    public static Drawing CardGuard() => new Drawing(-1.1f, -0.1f, 1.1f, 2.4f, 0f)
        .Circle(0f, 2.02f, 0.24f, Black).Line(-0.26f, 0.5f, -0.3f, 0.06f, 0.18f, Black).Line(0.26f, 0.5f, 0.3f, 0.06f, 0.18f, Black)
        .Box(0f, 1.05f, 1.3f, 1.75f, 0.14f, Ink)
        .Lit(0.06f)
        .Box(0f, 1.05f, 1.06f, 1.5f, 0.08f, WineDark, 0f, true)
        .Poly(Gold, 0.01f, true, 0f, 1.45f, 0.3f, 1.05f, 0f, 0.65f, -0.3f, 1.05f)
        .Poly(WineDark, 0.01f, true, 0f, 1.3f, 0.19f, 1.05f, 0f, 0.8f, -0.19f, 1.05f);

    // 敵人射出的撲克牌：冷青色
    public static Drawing CardShot() => new Drawing(-0.6f, -0.6f, 0.6f, 0.6f, 0f)
        .Box(0f, 0f, 0.26f, 0.38f, 0.04f, Cyan, 25f, true).Glow(0.3f, 0.6f);

    // 背景：賭場大廳。16 × 9，原點在畫面中央
    public static Drawing Hall()
    {
        var d = new Drawing(-8f, -4.5f, 8f, 4.5f, 0f)
            .Box(0f, 3.6f, 16f, 1.8f, 0f, Rgb.Hex(0x0d0810))
            .Box(0f, 2.2f, 16f, 1.6f, 0f, Rgb.Hex(0x220a18))
            .Box(0f, -1.6f, 16f, 6f, 0f, Rgb.Hex(0x1c0913));
        // 地毯往遠處收的金線，和橫向的距離線
        for (int i = -8; i <= 8; i++)
            d.Line(i * 0.62f, 1.4f, i * 2.3f, -4.6f, 0.02f, Rgb.Hex(0x4a2a1e), true);
        foreach (float y in new[] { 1.05f, 0.5f, -0.3f, -1.5f, -3.2f })
            d.Line(-8f, y, 8f, y, 0.02f, Rgb.Hex(0x4a2a1e), true);
        // 遠處一排吃角子老虎機的剪影，螢幕發著酒紅和金光
        for (int i = -7; i <= 7; i++)
        {
            float x = i * 1.08f, h = 1.05f + (i * i * 7 % 5) * 0.07f;
            d.Box(x, 1.4f + h / 2f, 0.8f, h, 0.1f, Rgb.Hex(0x100a12));
            d.Box(x, 1.4f + h * 0.62f, 0.5f, 0.24f, 0.04f, i % 3 == 0 ? Rgb.Hex(0xc79a3a) : Rgb.Hex(0x8c1736), 0f, true).Glow(0.16f, 0.35f);
        }
        d.Rim(Rgb.Hex(0x6b4a22), 0.03f, 0f, 1f);
        // 霓虹招牌：菱形、圓環和橫條
        d.Ring(-5.2f, 3.5f, 0.5f, 0.06f, Wine, true).Glow(0.35f, 0.45f);
        d.Poly(Gold, 0.01f, true, -5.2f, 3.82f, -4.98f, 3.5f, -5.2f, 3.18f, -5.42f, 3.5f).Glow(0.25f, 0.4f);
        d.Line(-2.2f, 3.75f, 2.2f, 3.75f, 0.06f, Gold, true).Glow(0.35f, 0.45f);
        d.Line(-1.6f, 3.5f, 1.6f, 3.5f, 0.04f, Wine, true).Glow(0.3f, 0.45f);
        d.Ring(5.2f, 3.5f, 0.5f, 0.06f, Gold, true).Glow(0.35f, 0.45f);
        d.Circle(5.2f, 3.5f, 0.16f, Wine, true).Glow(0.25f, 0.4f);
        return d;
    }

    static void Save(string folder, string name, Bitmap b)
    {
        File.WriteAllBytes(Path.Combine(folder, name + ".rgba"), b.Rgba);
        File.AppendAllText(Path.Combine(folder, "index.txt"), $"{name} {b.Width} {b.Height} {b.PivotX} {b.PivotY}\n");
    }

    static void Main(string[] a)
    {
        string folder = a[0]; float ppu = 120f;
        Directory.CreateDirectory(folder); File.Delete(Path.Combine(folder, "index.txt"));
        Save(folder, "hall", Hall().Render(ppu * 2)); Save(folder, "hero", Hero().Render(ppu * 2)); Save(folder, "arm1", AimUpperArm().Render(ppu * 2));
        Save(folder, "arm2", AimForearm().Render(ppu * 2)); Save(folder, "smg", Smg().Render(ppu * 2)); Save(folder, "flash", MuzzleFlash().Render(ppu * 2));
        Save(folder, "shell", Shell().Render(ppu * 2)); Save(folder, "table", Table().Render(ppu * 2)); Save(folder, "dice", DiceBot().Render(ppu * 2));
        Save(folder, "dealer", Dealer().Render(ppu * 2)); Save(folder, "guard", CardGuard().Render(ppu * 2)); Save(folder, "card", CardShot().Render(ppu * 2));
    }
}
