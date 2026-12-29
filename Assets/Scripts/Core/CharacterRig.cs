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

    /// <summary>Assets/Resources/character.json：現在用哪個角色（Characters 底下的資料夾名稱）。</summary>
    [Serializable]
    public class CharacterChoice
    {
        public string use;
    }

    /// <summary>一張圖片怎麼擺：高度（遊戲單位）和對位點（0 到 1，從左下角算）。</summary>
    [Serializable]
    public class PartRig
    {
        public float height = 1f;
        public float pivotX = 0.5f;
        public float pivotY = 0.5f;
    }

    /// <summary>一個角色的尺寸和關節位置。動作由程式算，角色只要提供圖片和這些數字。</summary>
    [Serializable]
    public class CharacterRig
    {
        public float scale = 1f;

        public PartRig peek = new PartRig();
        public PartRig duck = new PartRig();
        public PartRig upperArm = new PartRig();
        public PartRig forearm = new PartRig();
        public PartRig gun = new PartRig();
        public PartRig magazine = new PartRig();

        /// <summary>探頭時，槍的握把在身體上的位置。</summary>
        public Point2 aimGrip = new Point2();

        /// <summary>縮回時，槍的握把在身體上的位置。</summary>
        public Point2 restGrip = new Point2();
        /// <summary>縮回時槍的角度；0 是槍口朝上。</summary>
        public float restGunAngle;
        /// <summary>換彈時槍傾斜到的角度。</summary>
        public float reloadGunAngle;
        /// <summary>縮回時，會動的那隻手的肩膀位置。</summary>
        public Point2 shoulder = new Point2();
        public float upperArmLength = 0.4f;
        public float forearmLength = 0.4f;
        /// <summary>新彈匣從哪裡拿出來。</summary>
        public Point2 pouch = new Point2();
        /// <summary>地面高度，舊彈匣掉到這裡。</summary>
        public float groundY = -1.25f;

        // 以下是槍圖片上的位置，原點是握把
        public Point2 muzzle = new Point2();
        public Point2 magazineWell = new Point2();
        /// <summary>沒在換彈時，手扶在槍的哪裡。</summary>
        public Point2 supportHand = new Point2();
    }
}
