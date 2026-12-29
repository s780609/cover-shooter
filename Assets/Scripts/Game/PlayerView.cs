using CoverShooter.Core;
using UnityEngine;

namespace CoverShooter.Game
{
    /// <summary>
    /// 主角的動作：探頭瞄準、後座力、縮回、換彈、受擊閃紅。
    /// 長相和關節位置都來自 CharacterSkin，換角色不用改這裡。
    /// </summary>
    public sealed class PlayerView
    {
        private static readonly Vector2 PeekPosition = new Vector2(0f, -3.02f);
        private static readonly Vector2 DuckPosition = new Vector2(0f, -3.3f);
        private const float MaxAimAngle = 75f;

        private readonly Transform root;
        private readonly CharacterSkin skin;
        private readonly CharacterRig rig;
        private readonly Transform player;
        private readonly SpriteRenderer body, flash, gun, magazine, dropped, upperArm, forearm;
        private float recoil;
        private float hurt;

        public PlayerView(Transform root, CharacterSkin skin, int order)
        {
            this.root = root;
            this.skin = skin;
            rig = skin.Rig;

            player = new GameObject("Player").transform;
            player.SetParent(root, false);
            player.localPosition = DuckPosition;
            player.localScale = Vector3.one * rig.scale;
            body = ShapeFactory.NewRenderer("Body", player, skin.Duck, order);
            flash = ShapeFactory.NewRenderer("Flash", player, skin.DuckWhite, order + 1);
            dropped = ShapeFactory.NewRenderer("DroppedMagazine", player, skin.Magazine, order + 2);
            gun = ShapeFactory.NewRenderer("Gun", player, skin.Gun, order + 3);
            magazine = ShapeFactory.NewRenderer("Magazine", player, skin.Magazine, order + 4);
            upperArm = ShapeFactory.NewRenderer("UpperArm", player, skin.UpperArm, order + 5);
            forearm = ShapeFactory.NewRenderer("Forearm", player, skin.Forearm, order + 6);
        }

        /// <summary>槍口位置（遊戲座標）。</summary>
        public Vector2 Muzzle => root.InverseTransformPoint(gun.transform.TransformPoint(new Vector3(rig.muzzle.x, rig.muzzle.y, 0f)));

        public void Kick() => recoil = 1f;

        public void Hurt() => hurt = 1f;

        public void Sync(bool peeking, Weapon weapon, Vector2 aim, float dt)
        {
            body.sprite = peeking ? skin.Peek : skin.Duck;
            flash.sprite = peeking ? skin.PeekWhite : skin.DuckWhite;
            Vector2 target = peeking ? PeekPosition : DuckPosition;
            player.localPosition = Vector2.Lerp(player.localPosition, target, 1f - Mathf.Exp(-25f * dt));

            hurt = Mathf.Max(0f, hurt - dt * 6f);
            flash.color = new Color(1f, 0.35f, 0.35f, hurt * 0.75f);
            recoil = Mathf.Max(0f, recoil - dt * 12f);

            if (peeking)
                Aim(aim);
            else
                Pose(ReloadMotion.At(rig, weapon.IsReloading ? weapon.ReloadProgress : 0f));
        }

        private void Aim(Vector2 aim)
        {
            var grip = new Vector2(rig.aimGrip.x, rig.aimGrip.y);
            Vector2 direction = aim - ((Vector2)player.localPosition + grip * rig.scale);
            float angle = Mathf.Clamp(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f, -MaxAimAngle, MaxAimAngle);
            // 指標在角色下方時 Atan2 會跳到另一側
            if (direction.y < 0f)
                angle = direction.x < 0f ? MaxAimAngle : -MaxAimAngle;

            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            Vector3 position = (Vector3)grip + rotation * new Vector3(0f, -0.12f * recoil, 0f);
            Place(gun, position.x, position.y, angle, 1f);
            Vector3 well = position + rotation * new Vector3(rig.magazineWell.x, rig.magazineWell.y, 0f);
            Place(magazine, well.x, well.y, angle + 90f, 1f);
            // 探頭的身體圖已經畫了手臂
            upperArm.enabled = false;
            forearm.enabled = false;
            dropped.enabled = false;
        }

        private void Pose(ReloadPose pose)
        {
            Place(gun, pose.GunX, pose.GunY, pose.GunAngle, 1f);
            Place(magazine, pose.MagazineX, pose.MagazineY, pose.MagazineAngle, pose.MagazineVisible ? 1f : 0f);
            Place(dropped, pose.DropX, pose.DropY, pose.DropAngle, pose.DropAlpha);
            Place(upperArm, rig.shoulder.x, rig.shoulder.y, pose.UpperArmAngle, 1f);
            Place(forearm, pose.ElbowX, pose.ElbowY, pose.ForearmAngle, 1f);
        }

        private static void Place(SpriteRenderer part, float x, float y, float degrees, float alpha)
        {
            part.enabled = alpha > 0f;
            part.color = new Color(1f, 1f, 1f, alpha);
            part.transform.localPosition = new Vector3(x, y, 0f);
            part.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }
    }
}
