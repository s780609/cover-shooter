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
        /// <summary>腳底踩的高度（遊戲座標）。</summary>
        private const float GroundY = -4.2075f;
        /// <summary>縮回時整個人往下沉多少。</summary>
        private const float DuckDrop = 0.28f;
        /// <summary>沒有 duck 圖的角色，縮回時往下沉身高的幾成。</summary>
        private const float DuckDropWithoutImage = 0.4f;
        private const float MaxAimAngle = 75f;
        private static readonly Color HurtColor = new Color(1f, 0.35f, 0.35f);

        private readonly Transform root;
        private readonly CharacterSkin skin;
        private readonly CharacterRig rig;
        private readonly Transform player;
        private readonly SpriteRenderer body, gun, magazine, dropped, upperArm, forearm, flash;
        private readonly Vector2 peekPosition, duckPosition;
        private readonly FireMotion fire = new FireMotion();
        private Vector2 basePosition;
        private float hurt;
        private float clock;

        public PlayerView(Transform root, CharacterSkin skin, int order)
        {
            this.root = root;
            this.skin = skin;
            rig = skin.Rig;
            peekPosition = new Vector2(0f, GroundY - rig.groundY * rig.scale);
            duckPosition = peekPosition - new Vector2(0f, skin.HasOwnDuck ? DuckDrop : DuckDropWithoutImage * skin.Height * rig.scale);

            player = new GameObject("Player").transform;
            player.SetParent(root, false);
            player.localPosition = basePosition = duckPosition;
            player.localScale = Vector3.one * rig.scale;
            SpriteRenderer shadow = ShapeFactory.NewRenderer("Shadow", player, ShapeFactory.Circle, order - 1);
            shadow.color = new Color(0f, 0f, 0f, 0.5f);
            shadow.transform.localPosition = new Vector3(0f, rig.groundY, 0f);
            shadow.transform.localScale = new Vector3(1.3f, 0.26f, 1f);
            body = ShapeFactory.NewRenderer("Body", player, skin.Duck.Frames[0], order);
            dropped = ShapeFactory.NewRenderer("DroppedMagazine", player, skin.Magazine, order + 1);
            gun = ShapeFactory.NewRenderer("Gun", player, skin.Gun, order + 2);
            magazine = ShapeFactory.NewRenderer("Magazine", player, skin.Magazine, order + 3);
            upperArm = ShapeFactory.NewRenderer("UpperArm", player, skin.UpperArm, order + 4);
            forearm = ShapeFactory.NewRenderer("Forearm", player, skin.Forearm, order + 5);
            // 火光跟著槍轉，貼在槍口上
            flash = ShapeFactory.NewRenderer("MuzzleFlash", gun.transform, skin.MuzzleFlash, order + 6);
            flash.transform.localPosition = new Vector3(rig.muzzle.x, rig.muzzle.y, 0f);
            flash.enabled = false;
        }

        /// <summary>槍口位置（遊戲座標）。</summary>
        public Vector2 Muzzle => root.InverseTransformPoint(gun.transform.TransformPoint(new Vector3(rig.muzzle.x, rig.muzzle.y, 0f)));

        /// <summary>彈殼彈出來的位置（遊戲座標）。</summary>
        public Vector2 EjectPort => root.InverseTransformPoint(gun.transform.TransformPoint(new Vector3(rig.ejectPort.x, rig.ejectPort.y, 0f)));

        /// <summary>槍現在的角度，0 是槍口朝上。</summary>
        public float GunAngle => gun.transform.localEulerAngles.z;

        public void Kick() => fire.Fire();

        public void Hurt() => hurt = 1f;

        public void Sync(bool peeking, Weapon weapon, Vector2 aim, float dt)
        {
            clock += dt;
            fire.Update(dt);
            Vector2 target = peeking ? peekPosition : duckPosition;
            basePosition = Vector2.Lerp(basePosition, target, 1f - Mathf.Exp(-25f * dt));
            // 後座力把整個人往下壓一點
            player.localPosition = basePosition - new Vector2(0f, peeking ? fire.BodyPush * rig.scale : 0f);
            flash.enabled = peeking && fire.FlashVisible;

            hurt = Mathf.Max(0f, hurt - dt * 6f);
            body.color = Color.Lerp(Color.white, HurtColor, hurt);

            if (peeking)
            {
                body.sprite = skin.Peek.Looping(clock);
                Aim(aim);
            }
            else if (weapon.IsReloading && skin.Reload != null)
            {
                // 角色自己帶了整段換彈動畫：照換彈進度播一次，不用程式擺手和槍
                body.sprite = skin.Reload.Once(weapon.ReloadProgress);
                HideParts();
            }
            else
            {
                body.sprite = skin.Duck.Looping(clock);
                Pose(ReloadMotion.At(rig, weapon.IsReloading ? weapon.ReloadProgress : 0f));
            }
        }

        private void Aim(Vector2 aim)
        {
            var grip = new Vector2(rig.aimGrip.x, rig.aimGrip.y);
            Vector2 direction = aim - (basePosition + grip * rig.scale);
            float angle = Mathf.Clamp(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f, -MaxAimAngle, MaxAimAngle);
            // 指標在角色下方時 Atan2 會跳到另一側
            if (direction.y < 0f)
                angle = direction.x < 0f ? MaxAimAngle : -MaxAimAngle;

            // 後座力：沿槍管往後退、連射時抬高、每一發左右歪一下
            angle += fire.Twist;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            Vector3 position = (Vector3)grip + rotation * new Vector3(0f, -fire.Back, 0f) + new Vector3(0f, fire.Rise, 0f);
            Place(gun, position.x, position.y, angle, 1f);
            Vector3 well = position + rotation * new Vector3(rig.magazineWell.x, rig.magazineWell.y, 0f);
            Place(magazine, well.x, well.y, angle + 90f, 1f);
            dropped.enabled = false;

            float side = fire.FlashFlipped ? -1f : 1f;
            flash.transform.localScale = new Vector3(side * fire.FlashScale, fire.FlashScale, 1f);

            if (!rig.aimArm)
            {
                // 探頭的身體圖已經畫了手臂
                upperArm.enabled = false;
                forearm.enabled = false;
                return;
            }
            ArmPose arm = Arm.Solve(rig.aimShoulder.x, rig.aimShoulder.y, rig.upperArmLength, rig.forearmLength, position.x, position.y);
            Place(upperArm, rig.aimShoulder.x, rig.aimShoulder.y, arm.UpperArmAngle, 1f);
            Place(forearm, arm.ElbowX, arm.ElbowY, arm.ForearmAngle, 1f);
        }

        private void Pose(ReloadPose pose)
        {
            Place(gun, pose.GunX, pose.GunY, pose.GunAngle, 1f);
            Place(magazine, pose.MagazineX, pose.MagazineY, pose.MagazineAngle, pose.MagazineVisible ? 1f : 0f);
            Place(dropped, pose.DropX, pose.DropY, pose.DropAngle, pose.DropAlpha);
            float arm = rig.restArm ? 1f : 0f;
            Place(upperArm, rig.shoulder.x, rig.shoulder.y, pose.UpperArmAngle, arm);
            Place(forearm, pose.ElbowX, pose.ElbowY, pose.ForearmAngle, arm);
        }

        private void HideParts()
        {
            // 槍的位置還是要更新，下一發子彈才知道從哪裡飛出去
            Place(gun, rig.restGrip.x, rig.restGrip.y, rig.restGunAngle, 0f);
            magazine.enabled = false;
            dropped.enabled = false;
            upperArm.enabled = false;
            forearm.enabled = false;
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
