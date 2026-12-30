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
        /// <summary>準星離角色中線多遠才翻面。</summary>
        private const float MirrorDeadZone = 0.8f;
        private static readonly Color HurtColor = new Color(1f, 0.35f, 0.35f);

        private readonly Transform root;
        private readonly CharacterSkin skin;
        private readonly CharacterRig rig;
        private readonly Transform player;
        /// <summary>上半身：身體的上半、槍、手和火光，探頭時一起繞著腰轉。</summary>
        private readonly Transform upper;
        private readonly SpriteRenderer body, legs, gun, magazine, dropped, upperArm, forearm, flash;
        private readonly Vector2 peekPosition, duckPosition;
        private readonly FireMotion fire = new FireMotion();
        private Vector2 basePosition;
        private float hurt;
        private float clock;
        /// <summary>瞄準的方向帶著上半身轉了幾度，已經平滑過。</summary>
        private float turn;
        /// <summary>槍畫在身體圖上時，瞄左邊就把整個人左右翻面。</summary>
        private bool mirrored;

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
            SpriteRenderer shadow = ShapeFactory.NewRenderer("Shadow", player, ShapeFactory.Circle, order - 2);
            shadow.color = new Color(0f, 0f, 0f, 0.5f);
            shadow.transform.localPosition = new Vector3(0f, rig.groundY, 0f);
            shadow.transform.localScale = new Vector3(1.3f, 0.26f, 1f);
            upper = new GameObject("Upper").transform;
            upper.SetParent(player, false);
            legs = ShapeFactory.NewRenderer("Legs", player, skin.Peek.Lower != null ? skin.Peek.Lower[0] : null, order - 1);
            legs.enabled = false;
            body = ShapeFactory.NewRenderer("Body", upper, skin.Duck.Frames[0], order);
            dropped = ShapeFactory.NewRenderer("DroppedMagazine", player, skin.Magazine, order + 1);
            gun = ShapeFactory.NewRenderer("Gun", upper, skin.Gun, order + 2);
            magazine = ShapeFactory.NewRenderer("Magazine", upper, skin.Magazine, order + 3);
            upperArm = ShapeFactory.NewRenderer("UpperArm", upper, skin.UpperArm, order + 4);
            forearm = ShapeFactory.NewRenderer("Forearm", upper, skin.Forearm, order + 5);
            // 火光跟著槍轉，貼在槍口上
            flash = ShapeFactory.NewRenderer("MuzzleFlash", gun.transform, skin.MuzzleFlash, order + 6);
            flash.transform.localPosition = new Vector3(rig.muzzle.x, rig.muzzle.y, 0f);
            flash.enabled = false;
        }

        /// <summary>槍口位置（遊戲座標）。</summary>
        public Vector2 Muzzle => root.InverseTransformPoint(gun.transform.TransformPoint(new Vector3(rig.muzzle.x, rig.muzzle.y, 0f)));

        /// <summary>彈殼彈出來的位置（遊戲座標）。</summary>
        public Vector2 EjectPort => root.InverseTransformPoint(gun.transform.TransformPoint(new Vector3(rig.ejectPort.x, rig.ejectPort.y, 0f)));

        /// <summary>彈殼往哪個方向彈：槍的右側，角色翻面時跟著換邊。</summary>
        public Vector2 EjectDirection
        {
            get
            {
                Vector2 from = root.InverseTransformPoint(gun.transform.TransformPoint(Vector3.zero));
                Vector2 to = root.InverseTransformPoint(gun.transform.TransformPoint(new Vector3(1f, 0f, 0f)));
                return (to - from).normalized;
            }
        }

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
            body.color = legs.color = Color.Lerp(Color.white, HurtColor, hurt);

            if (peeking)
            {
                Clip clip = skin.Fire != null && fire.Recoiling ? skin.Fire : skin.Peek;
                int frame = clip.LoopingFrame(clock);
                body.sprite = clip.Frames[frame];
                legs.enabled = clip.Lower != null;
                if (clip.Lower != null)
                    legs.sprite = clip.Lower[frame];
                Aim(aim, dt);
                return;
            }
            StandStraight();
            if (weapon.IsReloading && skin.Reload != null)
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

        private void Aim(Vector2 aim, float dt)
        {
            var grip = new Vector2(rig.aimGrip.x, rig.aimGrip.y);
            if (!rig.aimGun)
            {
                // 準星在正前方時不要一直翻來翻去
                float side = aim.x - basePosition.x;
                if (Mathf.Abs(side) > MirrorDeadZone)
                    mirrored = side < 0f;
            }
            float facing = mirrored ? -1f : 1f;
            Vector2 direction = aim - (basePosition + new Vector2(grip.x * facing, grip.y) * rig.scale);
            float angle = Mathf.Clamp(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f, -MaxAimAngle, MaxAimAngle);
            // 指標在角色下方時 Atan2 會跳到另一側
            if (direction.y < 0f)
                angle = direction.x < 0f ? MaxAimAngle : -MaxAimAngle;

            turn = Mathf.Lerp(turn, angle / MaxAimAngle * rig.bend, 1f - Mathf.Exp(-18f * dt));
            float lean = 0f;
            if (rig.bend > 0f)
            {
                lean = turn + fire.Lean * facing;
                BendAtWaist(lean, facing, fire.Squash);
            }
            legs.transform.localScale = new Vector3(facing, 1f, 1f);
            dropped.enabled = false;
            float flip = fire.FlashFlipped ? -1f : 1f;
            flash.transform.localScale = new Vector3(flip * fire.FlashScale, fire.FlashScale, 1f);

            if (!rig.aimGun)
            {
                // 槍畫在圖上了；看不見的槍還是要擺好，火光、子彈和彈殼才知道從哪裡出來
                Place(gun, grip.x, grip.y, rig.aimGunAngle, 0f);
                magazine.enabled = false;
                upperArm.enabled = false;
                forearm.enabled = false;
                return;
            }

            // 槍掛在上半身底下，要扣掉上半身已經轉的角度才會指著準星
            angle -= lean;
            // 後座力：沿槍管往後退、連射時抬高、每一發左右歪一下
            angle += fire.Twist;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            Vector3 position = (Vector3)grip + rotation * new Vector3(0f, -fire.Back, 0f) + new Vector3(0f, fire.Rise, 0f);
            Place(gun, position.x, position.y, angle, 1f);
            Vector3 well = position + rotation * new Vector3(rig.magazineWell.x, rig.magazineWell.y, 0f);
            Place(magazine, well.x, well.y, angle + 90f, 1f);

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

        /// <summary>上半身繞著腰轉、被壓扁、左右翻面，腰的位置不動。</summary>
        private void BendAtWaist(float degrees, float facing, float squash)
        {
            var scale = new Vector3(facing, squash, 1f);
            Quaternion rotation = Quaternion.Euler(0f, 0f, degrees);
            upper.localScale = scale;
            upper.localRotation = rotation;
            upper.localPosition = new Vector3(0f, rig.waistY, 0f) - rotation * new Vector3(0f, rig.waistY * squash, 0f);
        }

        private void StandStraight()
        {
            legs.enabled = false;
            turn = 0f;
            upper.localPosition = Vector3.zero;
            upper.localRotation = Quaternion.identity;
            upper.localScale = Vector3.one;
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
