using System;

namespace CoverShooter.Core
{
    // 欄位名稱等於 character.json 的鍵，讀法和 Balance 一樣。
    // 座標單位是遊戲單位，原點是身體圖片的對位點，x 往右、y 往上。角度是逆時針的度數。

    [Serializable]
    public class Point2
    {
        public float x;
        public float y;
    }

    /// <summary>Assets/StreamingAssets/character.json：現在用哪個角色（Characters 底下的資料夾名稱）。</summary>
    [Serializable]
    public class CharacterChoice
    {
        public string use;
    }

    /// <summary>Tools/build_characters.py 把 GIF 拆成格子圖時寫下的說明。</summary>
    [Serializable]
    public class SheetInfo
    {
        public int columns;
        public int rows;
        public int count;
        /// <summary>格子圖上每一格的大小（像素），不含留白。</summary>
        public int frameWidth;
        public int frameHeight;
        public int padding;
        /// <summary>原本 GIF 的大小；格子太多時每格會縮小。</summary>
        public int sourceWidth;
        public int sourceHeight;
        /// <summary>每一格停留幾秒。</summary>
        public float[] durations;
    }

    /// <summary>一張圖片怎麼擺：高度（遊戲單位）和對位點（0 到 1，從左下角算）。</summary>
    [Serializable]
    public class PartRig
    {
        /// <summary>0 表示自動：peek 用預設身高，其他圖用和 peek 一樣的比例。</summary>
        public float height;
        public float pivotX = 0.5f;
        public float pivotY = 0.5f;
    }

    /// <summary>
    /// 一個角色的尺寸和關節位置。動作由程式算，角色只要提供圖片和這些數字。
    /// 這裡的預設值給沒有 character.json 的角色用：對位點在腳底中央，比例照預設角色。
    /// </summary>
    [Serializable]
    public class CharacterRig
    {
        /// <summary>peek 沒指定高度時的身高。</summary>
        public const float DefaultHeight = 3.3f;

        public float scale = 1f;

        public PartRig peek = new PartRig { pivotY = 0f };
        /// <summary>開火那一瞬間的身體；沒有 fire 圖就只用 peek 搭配程式的後座力。</summary>
        public PartRig fire = new PartRig { pivotY = 0f };
        public PartRig duck = new PartRig { pivotY = 0f };
        public PartRig reload = new PartRig { pivotY = 0f };
        public PartRig upperArm = new PartRig { pivotY = 0.75f };
        public PartRig forearm = new PartRig { pivotY = 0.7561f };
        public PartRig gun = new PartRig { pivotY = 0.2857f };
        public PartRig magazine = new PartRig();
        /// <summary>槍口火光：對位點是圖的底邊中央，貼在槍口上。</summary>
        public PartRig muzzleFlash = new PartRig { height = 1.2f, pivotY = 0f };
        public PartRig shell = new PartRig { height = 0.24f };

        /// <summary>探頭時，槍的握把在身體上的位置。</summary>
        public Point2 aimGrip = new Point2 { x = 0.5f, y = 1.75f };

        /// <summary>探頭的身體圖已經把槍畫在手上時設成 false，遊戲就不再疊一把槍。</summary>
        public bool aimGun = true;
        /// <summary>aimGun 是 false 時，圖上那把槍的角度；0 是槍口朝上，往右歪是負的。</summary>
        public float aimGunAngle;
        /// <summary>腰的高度：探頭時從這裡分成上下半身，上半身跟著瞄準和後座力轉。</summary>
        public float waistY;
        /// <summary>瞄準最旁邊時上半身轉幾度；0 表示不分上下半身。</summary>
        public float bend;

        /// <summary>縮回時，槍的握把在身體上的位置。</summary>
        public Point2 restGrip = new Point2 { x = 0.27f, y = 1.12f };
        /// <summary>縮回時槍的角度；0 是槍口朝上。</summary>
        public float restGunAngle = -30f;
        /// <summary>換彈時槍傾斜到的角度。</summary>
        public float reloadGunAngle = -56f;
        /// <summary>縮回時，會動的那隻手的肩膀位置。</summary>
        public Point2 shoulder = new Point2 { x = 0.02f, y = 1.29f };
        /// <summary>縮回時手肘往哪一側彎：false 往畫面左邊，true 往右邊。</summary>
        public bool elbowOut;
        public float upperArmLength = 0.4f;
        public float forearmLength = 0.42f;
        /// <summary>新彈匣從哪裡拿出來。</summary>
        public Point2 pouch = new Point2 { x = -0.2f, y = 0.79f };
        /// <summary>地面（腳底）的高度；角色會站在這條線上，舊彈匣也掉到這裡。</summary>
        public float groundY;

        // 以下是槍圖片上的位置，原點是握把
        public Point2 muzzle = new Point2 { x = 0f, y = 1.1f };
        public Point2 magazineWell = new Point2 { x = 0.2f, y = 0.12f };
        /// <summary>沒在換彈時，手扶在槍的哪裡。</summary>
        public Point2 supportHand = new Point2 { x = 0.02f, y = 0.36f };
        /// <summary>彈殼從 gun.png 的哪裡彈出來，從握把算。</summary>
        public Point2 ejectPort = new Point2 { x = 0.1f, y = 0.4f };

        /// <summary>探頭的身體圖沒有畫拿槍的手時設成 true，遊戲會用 upper_arm 和 forearm 接到槍上。</summary>
        public bool aimArm;
        /// <summary>縮回的身體圖已經畫了兩隻手時設成 false，遊戲就不再疊一隻會動的手；換彈時只有槍和彈匣在動。</summary>
        public bool restArm = true;
        /// <summary>探頭時拿槍那隻手的肩膀位置。</summary>
        public Point2 aimShoulder = new Point2 { x = 0.3f, y = 2.2f };
    }
}
