using System.Collections.Generic;
using CoverShooter.Art;
using CoverShooter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CoverShooter.Game
{
    public enum HudAction { None, Start, Restart, ToggleSound, PickCard, ChooseFirst, ChooseSecond, ChooseThird }

    /// <summary>
    /// 所有介面。畫布是 1600 × 900 的 World Space Canvas，縮放 0.01，
    /// 所以畫布座標除以 100 就是遊戲座標，不受解析度影響。
    /// </summary>
    public sealed class Hud
    {
        private const float UnitsPerGameUnit = 100f;
        private const int CanvasOrder = 2000;
        private const float BarWidth = 340f;

        private static readonly Color PanelColor = new Color(0.1f, 0.05f, 0.08f, 0.96f);
        private static readonly Color AccentColor = new Color(0.95f, 0.76f, 0.31f);
        private static readonly Color TextColor = new Color(0.97f, 0.94f, 0.87f);
        private static readonly Color MutedColor = new Color(0.76f, 0.66f, 0.62f);
        private static readonly Color DarkText = new Color(0.09f, 0.05f, 0.07f);
        private static readonly Color HealthColor = new Color(0.95f, 0.76f, 0.31f);
        private static readonly Color CoverColor = new Color(0.93f, 0.88f, 0.76f);
        private static readonly Color DangerColor = new Color(0.93f, 0.16f, 0.3f);

        private readonly Font font;
        private readonly PressTracker presses = new PressTracker();
        private readonly List<HudButton> buttons = new List<HudButton>();

        private readonly GameObject startScreen, fightScreen, chooseScreen, endScreen, shade;
        private readonly RectTransform root;
        private readonly List<Pin> pins = new List<Pin>();
        private bool laidOut, portrait;
        private const float PortraitCardScale = 0.85f;
        private readonly CardShow cardShow = new CardShow();
        private bool choiceSent;
        private readonly Bar health, cover, bossHealth, bossBreak;
        private readonly Text ammo, ammoHint, wave, banner, endTitle, endDetail, soundLabel;
        private readonly GameObject bossPanel, breakPanel;
        private readonly RectTransform crosshair;
        private readonly RectTransform[] crosshairTicks = new RectTransform[4];
        private readonly Image[] crosshairImages;
        private readonly Image reloadRing;
        private readonly Card[] cards = new Card[Upgrades.OfferCount];

        private GameObject currentScreen;
        private float bannerTime;
        private float spread;

        public Hud(Transform parent)
        {
            font = Resources.Load<Font>("Fonts/NotoSansTC-Game");
            if (font == null)
                Debug.LogError("找不到字型 Resources/Fonts/NotoSansTC-Game");

            var canvasObject = new GameObject("Hud", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = CanvasOrder;
            // 文字用兩倍解析度產生，放大到全螢幕才清楚
            canvasObject.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            root = (RectTransform)canvasObject.transform;
            // 畫布剛建立時是螢幕模式，Unity 可能已經改過它的位置，要在切換後重設
            root.localPosition = Vector3.zero;
            root.localScale = Vector3.one / UnitsPerGameUnit;

            shade = NewImage("Shade", root, 0f, 0f, 1700f, 1700f, ShapeFactory.Square, new Color(0.05f, 0.02f, 0.04f, 0.82f)).gameObject;

            // 戰鬥中的資訊
            fightScreen = NewGroup("Fight", root);
            // 直式時手指多半在畫面下半部，所以資訊全部搬到上面牆壁的位置
            Transform bars = Pinned(NewGroup("Bars", fightScreen.transform), 350f, 1055f).transform;
            health = new Bar(this, bars, "生命", -585f, -365f, HealthColor);
            cover = new Bar(this, bars, "賭桌", -585f, -412f, CoverColor);
            wave = NewText("Wave", fightScreen.transform, -640f, 405f, 280f, 50f, 30, TextAnchor.MiddleLeft, TextColor);
            Pinned(wave.gameObject, -290f, 755f);
            Transform ammoGroup = Pinned(NewGroup("Ammo", fightScreen.transform), -350f, 1055f).transform;
            ammo = NewText("Ammo", ammoGroup, 620f, -365f, 300f, 70f, 52, TextAnchor.MiddleRight, TextColor);
            ammoHint = NewText("AmmoHint", ammoGroup, 570f, -412f, 400f, 40f, 24, TextAnchor.MiddleRight, MutedColor);

            bossPanel = Pinned(NewGroup("Boss", fightScreen.transform), 0f, 167f);
            NewText("Name", bossPanel.transform, 0f, 418f, 600f, 36f, 26, TextAnchor.MiddleCenter, TextColor).text = "失控老虎機";
            bossHealth = new Bar(this, bossPanel.transform, 0f, 388f, 640f, 18f, DangerColor);
            breakPanel = NewGroup("Break", bossPanel.transform);
            NewText("Hint", breakPanel.transform, 0f, 322f, 700f, 36f, 26, TextAnchor.MiddleCenter, AccentColor).text = "打轉輪可以打斷 777！";
            bossBreak = new Bar(this, breakPanel.transform, 0f, 356f, 420f, 14f, AccentColor);

            // 準心
            var crosshairObject = NewGroup("Crosshair", fightScreen.transform);
            crosshair = (RectTransform)crosshairObject.transform;
            reloadRing = NewImage("Reload", crosshair, 0f, 0f, 92f, 92f, ShapeFactory.Ring, CoverColor);
            reloadRing.type = Image.Type.Filled;
            reloadRing.fillMethod = Image.FillMethod.Radial360;
            reloadRing.fillOrigin = (int)Image.Origin360.Top;
            var images = new List<Image> { NewImage("Dot", crosshair, 0f, 0f, 7f, 7f, ShapeFactory.Circle, Color.white) };
            for (int i = 0; i < 4; i++)
            {
                Image tick = NewImage("Tick", crosshair, 0f, 0f, i % 2 == 0 ? 20f : 5f, i % 2 == 0 ? 5f : 20f, ShapeFactory.Square, Color.white);
                crosshairTicks[i] = tick.rectTransform;
                images.Add(tick);
            }
            crosshairImages = images.ToArray();

            // 開始畫面
            startScreen = NewGroup("Start", root);
            NewText("Title", startScreen.transform, 0f, 275f, 1200f, 150f, 110, TextAnchor.MiddleCenter, TextColor).text = "失控賭場";
            NewText("Story", startScreen.transform, 0f, 175f, 1200f, 50f, 32, TextAnchor.MiddleCenter, AccentColor).text = "霓虹賭場的機器人失控了，守住你的賭桌！";
            NewText("Help", startScreen.transform, 0f, 45f, 1200f, 170f, 32, TextAnchor.MiddleCenter, TextColor).text =
                "按住：探頭射擊，朝準星位置開火\n放開：縮回賭桌後面，自動換彈\n看到青色的線和飛來的牌，就趕快放開";
            NewButton("StartButton", startScreen.transform, 0f, -130f, 340f, 100f, "開始", HudAction.Start);

            // 三選一
            chooseScreen = NewGroup("Choose", root);
            Text chooseTitle = NewText("Title", chooseScreen.transform, 0f, 330f, 1200f, 80f, 60, TextAnchor.MiddleCenter, TextColor);
            chooseTitle.text = "選一張牌";
            Pinned(chooseTitle.gameObject, 0f, 690f);
            // 橫式三張並排，直式由上往下疊
            for (int i = 0; i < cards.Length; i++)
                cards[i] = new Card(this, chooseScreen.transform, (i - 1) * 460f, -30f - (i - 1) * 428f, HudAction.ChooseFirst + i);

            // 結束畫面
            endScreen = NewGroup("End", root);
            endTitle = NewText("Title", endScreen.transform, 0f, 190f, 1300f, 130f, 92, TextAnchor.MiddleCenter, TextColor);
            endDetail = NewText("Detail", endScreen.transform, 0f, 70f, 1300f, 60f, 36, TextAnchor.MiddleCenter, MutedColor);
            NewButton("RestartButton", endScreen.transform, 0f, -110f, 340f, 100f, "再玩一次", HudAction.Restart);

            banner = NewText("Banner", root, 0f, 255f, 1400f, 90f, 64, TextAnchor.MiddleCenter, Color.white);

            HudButton sound = NewButton("Sound", root, 700f, 405f, 150f, 54f, "音效 開", HudAction.ToggleSound);
            sound.SetColor(PanelColor);
            sound.Label.color = TextColor;
            sound.Label.fontSize = 24;
            soundLabel = sound.Label;
            Pinned(sound.Panel, 350f, 755f);

            SetPortrait(false);
        }

        /// <summary>手指是從按鈕上按下的，這段期間不能拿來射擊。</summary>
        public bool IsPressingButton => presses.PressedOn >= 0;

        public void ResetPresses() => presses.Reset();

        /// <summary>手機直立時畫布換成 9 × 16，釘住的元件搬到直式的位置。</summary>
        public void SetPortrait(bool value)
        {
            if (laidOut && portrait == value)
                return;
            laidOut = true;
            portrait = value;
            root.sizeDelta = (value ? new Vector2(9f, 16f) : new Vector2(16f, 9f)) * UnitsPerGameUnit;
            foreach (Pin pin in pins)
            {
                pin.Rect.anchoredPosition = value ? pin.Portrait : pin.Landscape;
                pin.Rect.localScale = Vector3.one * (value ? pin.PortraitScale : 1f);
            }
            // 版面換了，按到一半的按鈕不算
            presses.Reset();
        }

        /// <summary>記下這個元件在直式時要放哪裡、縮放多少；橫式的位置就是它現在的位置。</summary>
        private GameObject Pinned(GameObject item, float portraitX, float portraitY, float portraitScale = 1f)
        {
            var rect = (RectTransform)item.transform;
            pins.Add(new Pin { Rect = rect, Landscape = rect.anchoredPosition, Portrait = new Vector2(portraitX, portraitY), PortraitScale = portraitScale });
            return item;
        }

        private sealed class Pin
        {
            public RectTransform Rect;
            public Vector2 Landscape, Portrait;
            public float PortraitScale;
        }

        public void ShowSound(bool on) => soundLabel.text = on ? "音效 開" : "音效 關";

        public void ShowBanner(string text, Color color)
        {
            banner.text = text;
            banner.color = color;
            bannerTime = 1.6f;
        }

        public void Kick() => spread = Mathf.Min(1.5f, spread + 0.45f);

        /// <summary>處理按鈕，回傳這次被點選的動作。</summary>
        public HudAction UpdateButtons(PointerInput pointer)
        {
            int hovered = -1;
            for (int i = 0; i < buttons.Count; i++)
            {
                if (pointer.Inside && buttons[i].IsVisible && buttons[i].Contains(pointer.Position))
                    hovered = i;
            }
            int clicked = presses.Update(pointer.Held, hovered);
            for (int i = 0; i < buttons.Count; i++)
                buttons[i].ShowState(i == hovered, i == hovered && i == presses.PressedOn);

            // 選中的牌轉完、其他的燒完，才真的套用強化
            if (currentScreen == chooseScreen && cardShow.IsDone && !choiceSent)
            {
                choiceSent = true;
                return HudAction.ChooseFirst + cardShow.Picked;
            }
            HudAction action = clicked >= 0 ? buttons[clicked].Action : HudAction.None;
            if (action >= HudAction.ChooseFirst)
                return cardShow.Pick(action - HudAction.ChooseFirst) ? HudAction.PickCard : HudAction.None;
            return action;
        }

        /// <param name="finishing">一波的最後一擊還在慢動作播放：先留在戰鬥畫面，播完才換下一個畫面。</param>
        public void Sync(GameSession session, Vector2 aim, float dt, bool finishing = false)
        {
            SessionPhase phase = session.Phase;
            if (finishing && (phase == SessionPhase.ChoosingUpgrade || phase == SessionPhase.Won))
                phase = SessionPhase.Fighting;
            SwitchTo(ScreenFor(phase));
            shade.SetActive(phase != SessionPhase.Fighting);

            if (phase == SessionPhase.Fighting)
                SyncFight(session, aim, dt);
            else if (phase == SessionPhase.ChoosingUpgrade)
                SyncCards(session.Offers, dt);
            else if (phase == SessionPhase.Won || phase == SessionPhase.Lost)
                SyncEnd(session);

            bannerTime = Mathf.Max(0f, bannerTime - dt);
            Color color = banner.color;
            color.a = Mathf.Clamp01(bannerTime * 2.5f);
            banner.color = color;
            banner.enabled = bannerTime > 0f && phase == SessionPhase.Fighting;
        }

        private GameObject ScreenFor(SessionPhase phase)
        {
            switch (phase)
            {
                case SessionPhase.Ready:
                    return startScreen;
                case SessionPhase.Fighting:
                    return fightScreen;
                case SessionPhase.ChoosingUpgrade:
                    return chooseScreen;
                default:
                    return endScreen;
            }
        }

        private void SwitchTo(GameObject screen)
        {
            if (currentScreen == screen)
                return;
            currentScreen = screen;
            if (screen == chooseScreen)
            {
                // 發一手新的牌
                cardShow.Begin();
                choiceSent = false;
            }
            foreach (GameObject other in new[] { startScreen, fightScreen, chooseScreen, endScreen })
                other.SetActive(other == screen);
            // 手指可能從上一個畫面就按著，不能讓它誤點新畫面的按鈕
            presses.Reset();
        }

        private void SyncFight(GameSession session, Vector2 aim, float dt)
        {
            Defender defender = session.Defender;
            health.Set(defender.Health / defender.MaxHealth, $"{Mathf.CeilToInt(defender.Health)}");
            cover.Set(defender.Cover / defender.MaxCover, $"{Mathf.CeilToInt(defender.Cover)}");
            health.SetColor(defender.Health < defender.MaxHealth * 0.3f ? DangerColor : HealthColor);
            cover.SetColor(defender.Cover < defender.MaxCover * 0.25f ? DangerColor : CoverColor);
            wave.text = $"第 {session.WaveNumber} / {session.WaveCount} 波";

            Weapon weapon = session.Weapon;
            bool empty = weapon.Ammo == 0;
            ammo.text = $"{weapon.Ammo} / {weapon.MagazineSize}";
            ammo.color = empty ? DangerColor : TextColor;
            ammoHint.text = weapon.IsReloading ? "換彈中" : empty ? "沒子彈了，放開換彈" : "";
            ammoHint.color = empty && !weapon.IsReloading ? DangerColor : MutedColor;

            crosshair.anchoredPosition = aim * UnitsPerGameUnit;
            spread = Mathf.Max(0f, spread - dt * 5f);
            float gap = 24f + spread * 16f;
            for (int i = 0; i < crosshairTicks.Length; i++)
            {
                float angle = i * Mathf.PI / 2f;
                crosshairTicks[i].anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * gap;
            }
            Color color = empty ? DangerColor : session.IsPeeking ? Color.white : new Color(1f, 1f, 1f, 0.6f);
            foreach (Image image in crosshairImages)
                image.color = color;
            reloadRing.enabled = weapon.IsReloading;
            reloadRing.fillAmount = weapon.ReloadProgress;

            Boss boss = FindBoss(session);
            bossPanel.SetActive(boss != null);
            if (boss != null)
            {
                bossHealth.Set(boss.Health / boss.MaxHealth, null);
                bool charging = boss.State == EnemyState.Charging;
                breakPanel.SetActive(charging);
                if (charging)
                    bossBreak.Set(boss.BreakRatio, null);
            }
        }

        private static Boss FindBoss(GameSession session)
        {
            foreach (Enemy enemy in session.Enemies)
            {
                if (enemy is Boss boss)
                    return boss;
            }
            return null;
        }

        private void SyncCards(IReadOnlyList<UpgradeOption> offers, float dt)
        {
            cardShow.Update(dt);
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Show(i < offers.Count ? offers[i] : null);
                cards[i].Apply(cardShow.Pose(i), portrait ? PortraitCardScale : 1f);
            }
        }

        private void SyncEnd(GameSession session)
        {
            bool won = session.Phase == SessionPhase.Won;
            endTitle.text = won ? "賭場守住了！" : "賭桌失守";
            endTitle.color = won ? AccentColor : DangerColor;
            endDetail.text = won ? "失控老虎機已經停機，辛苦了" : $"撐到第 {session.WaveNumber} 波，記得看到青色的線就縮回去";
        }

        private static GameObject NewGroup(string name, Transform parent)
        {
            var group = new GameObject(name, typeof(RectTransform));
            Place((RectTransform)group.transform, parent, 0f, 0f, 0f, 0f);
            return group;
        }

        private static void Place(RectTransform rect, Transform parent, float x, float y, float width, float height)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static Image NewImage(string name, Transform parent, float x, float y, float width, float height, Sprite sprite, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            Place(image.rectTransform, parent, x, y, width, height);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Image NewPanel(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            Image image = NewImage(name, parent, x, y, width, height, ShapeFactory.RoundedPanel, color);
            image.type = Image.Type.Sliced;
            return image;
        }

        private Text NewText(string name, Transform parent, float x, float y, float width, float height, int size, TextAnchor anchor, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            Place(text.rectTransform, parent, x, y, width, height);
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1.1f;
            text.raycastTarget = false;
            return text;
        }

        private HudButton NewButton(string name, Transform parent, float x, float y, float width, float height, string label, HudAction action)
        {
            Image image = NewPanel(name, parent, x, y, width, height, AccentColor);
            Text text = NewText("Label", image.transform, 0f, 0f, width, height, 44, TextAnchor.MiddleCenter, DarkText);
            text.text = label;
            var button = new HudButton(image, text, action);
            buttons.Add(button);
            return button;
        }

        /// <summary>按鈕。點選由 PressTracker 判定，不用 EventSystem。</summary>
        private sealed class HudButton
        {
            private readonly Image image;
            private Color color;

            public HudButton(Image image, Text label, HudAction action)
            {
                this.image = image;
                Label = label;
                Action = action;
                color = image.color;
            }

            public Text Label { get; }
            public HudAction Action { get; }
            public GameObject Panel => image.gameObject;
            public Image Image => image;
            public bool IsVisible => image.gameObject.activeInHierarchy;

            /// <summary>每次都照現在的位置算：直式和橫式的位置、大小不一樣。</summary>
            public bool Contains(Vector2 point)
            {
                RectTransform rect = image.rectTransform;
                Vector2 size = rect.sizeDelta * (rect.localScale.x / UnitsPerGameUnit);
                return new Rect(rect.anchoredPosition / UnitsPerGameUnit - size / 2f, size).Contains(point);
            }

            public void SetColor(Color value) => color = value;

            /// <summary>整塊換成一張圖，不再用圓角色塊。</summary>
            public void SetPicture(Sprite sprite)
            {
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                color = Color.white;
            }

            public void ShowState(bool hovered, bool pressed)
            {
                image.color = pressed ? Color.Lerp(color, Color.black, 0.2f) : hovered ? Color.Lerp(color, Color.white, 0.15f) : color;
                // 縮放留給版面用（直式的牌比較小），按下去只變暗
            }
        }

        private sealed class Card
        {
            private static readonly Color Ember = new Color(1f, 0.55f, 0.15f);
            private static readonly Color Ash = new Color(0.12f, 0.05f, 0.05f);

            private readonly GameObject root;
            private readonly HudButton button;
            private readonly Image icon;
            private readonly Text title, description;
            private readonly Sprite front, back;
            private readonly Image.Type frontType;
            private string shownId;

            public Card(Hud hud, Transform parent, float x, float portraitY, HudAction action)
            {
                button = hud.NewButton("Card", parent, x, -20f, 410f, 480f, "", action);
                hud.Pinned(button.Panel, 0f, portraitY, PortraitCardScale);
                button.SetColor(PanelColor);
                Sprite picture = ThemeArt.Get(ThemeImages.CardFront);
                if (picture != null)
                    button.SetPicture(picture);
                front = button.Image.sprite;
                frontType = button.Image.type;
                back = ThemeArt.Get(ThemeImages.CardBack, () => ShapeFactory.Figure("cardBack", Figures.CardBack, 100f));
                Transform panel = button.Label.transform.parent;
                root = panel.gameObject;
                icon = NewImage("Icon", panel, 0f, 95f, 190f, 190f, null, Color.white);
                title = hud.NewText("Title", panel, 0f, -60f, 390f, 60f, 44, TextAnchor.MiddleCenter, TextColor);
                description = hud.NewText("Description", panel, 0f, -135f, 390f, 50f, 32, TextAnchor.MiddleCenter, AccentColor);
            }

            /// <summary>照演出的進度擺牌：翻面、被選中時放大、沒被選中的燒掉。</summary>
            public void Apply(CardPose pose, float layoutScale)
            {
                Image image = button.Image;
                image.sprite = pose.FaceUp ? front : back;
                image.type = pose.FaceUp ? frontType : Image.Type.Simple;
                icon.enabled = title.enabled = description.enabled = pose.FaceUp;

                // 燒掉：先變成火的顏色，再變成灰、縮小、消失
                float burn = pose.Burn;
                Color tint = burn < 0.35f ? Color.Lerp(Color.white, Ember, burn / 0.35f) : Color.Lerp(Ember, Ash, (burn - 0.35f) / 0.65f);
                float alpha = 1f - Mathf.Clamp01((burn - 0.45f) / 0.55f);
                // 牌背是整張圖，不能被按鈕的底色染暗
                Color baseColor = pose.FaceUp ? image.color : Color.white;
                image.color = new Color(baseColor.r * tint.r, baseColor.g * tint.g, baseColor.b * tint.b, baseColor.a * alpha);
                icon.color = new Color(tint.r, tint.g, tint.b, alpha);
                title.color = Fade(TextColor, tint, alpha);
                description.color = Fade(AccentColor, tint, alpha);

                float size = layoutScale * (1f + 0.1f * pose.Lift) * (1f - 0.25f * burn);
                image.rectTransform.localScale = new Vector3(size * Mathf.Max(0.02f, pose.Width), size, 1f);
            }

            private static Color Fade(Color color, Color tint, float alpha) =>
                new Color(color.r * tint.r, color.g * tint.g, color.b * tint.b, alpha);

            public void Show(UpgradeOption offer)
            {
                root.SetActive(offer != null);
                if (offer == null || shownId == offer.Id)
                    return;
                shownId = offer.Id;
                string id = offer.Id;
                icon.sprite = ThemeArt.Get(ThemeImages.Icon(id), () => ShapeFactory.Figure("icon/" + id, () => Icons.Upgrade(id), 160f));
                title.text = offer.Title;
                description.text = offer.Description;
            }
        }

        private sealed class Bar
        {
            private readonly RectTransform fill;
            private readonly Image fillImage;
            private readonly Text value;
            private readonly float width;

            /// <summary>左邊有名稱、右邊有數字的橫條。</summary>
            public Bar(Hud hud, Transform parent, string label, float x, float y, Color color)
                : this(hud, parent, x, y, BarWidth, 26f, color)
            {
                hud.NewText("Label", parent, x - BarWidth / 2f + 12f, y, 0f, 30f, 20, TextAnchor.MiddleLeft, DarkText).text = label;
                value = hud.NewText("Value", parent, x + BarWidth / 2f + 46f, y, 70f, 30f, 26, TextAnchor.MiddleLeft, TextColor);
            }

            public Bar(Hud hud, Transform parent, float x, float y, float width, float height, Color color)
            {
                this.width = width;
                NewImage("Back", parent, x, y, width + 8f, height + 8f, ShapeFactory.Square, new Color(0.06f, 0.03f, 0.05f, 0.85f));
                fillImage = NewImage("Fill", parent, x - width / 2f, y, width, height, ShapeFactory.Square, color);
                fill = fillImage.rectTransform;
                fill.pivot = new Vector2(0f, 0.5f);
            }

            public void Set(float ratio, string text)
            {
                fill.sizeDelta = new Vector2(width * Mathf.Clamp01(ratio), fill.sizeDelta.y);
                if (value != null)
                    value.text = text;
            }

            public void SetColor(Color color) => fillImage.color = color;
        }
    }
}
