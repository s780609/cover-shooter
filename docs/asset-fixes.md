> **這份是舊畫風（剪影加輪廓光）的檢查結果，已經不適用。** 現在的畫風和提示詞看 [`assets.md`](assets.md)。

# 素材修正說明（第一版素材的檢查結果）

檢查的是 `Assets/StreamingAssets/Themes/casino/` 的 26 張圖。**檔名、大小、去背全部正確**，遊戲都讀得到，不用改尺寸。要改的是下面三件事，照重要程度排：

1. **太暗**：幾乎每張圖的身體都是純黑、輪廓光又細又暗，放在同樣很暗的賭場裡看不清楚。敵人的子彈最嚴重，那是玩家最需要看到的東西。
2. **位置對不上**：Boss 的轉輪窗口、發牌機器人出牌的手。
3. **形狀**：四張掩體不像同一張桌子、金幣不是金色、幾個圖示看不出是什麼。

背景的牆地交界不用重畫：遊戲現在會自動把交界對到敵人走出來的位置（見最後一節）。

重產完可以自己先檢查：

```bash
python3 Tools/theme_check.py
```

它會列出每張圖的大小和亮度，標「太暗」的就是還不夠。

---

## 一、每張圖都要加的一段（解決「太暗」）

把這段接在每一張角色、物件圖的提示詞後面。原本的風格說明（`docs/assets.md` 的 STYLE 那段）照用。

```
BRIGHTNESS — this is the most important rule:
The image will be shown small, on a very dark wine-black floor (#1E080C). It must read clearly there.
- Do NOT fill the body with pure black. Fill it with dark charcoal-wine (#3A2430 to #4A2E3A), clearly lighter than the floor.
- The rim light must be THICK and BRIGHT: a bold continuous band about 4% of the image width, running along the whole top edge and one whole side of every shape. Use full-brightness gold (#FFD36A) and hot wine-red (#FF3B5C), not dim or desaturated versions.
- Add 2 or 3 large bright accent shapes inside the silhouette (eyes, emblems, panels) in the same bright gold or red.
- At least one fifth of the visible area must be bright. If the picture looks like a black blob when you squint, it is wrong.
```

自己檢查的方法：把圖貼在顏色 `#1E080C` 的底上、縮到實際大小的一半，瞇著眼還認得出是什麼，才算夠亮。

---

## 二、逐張檢查結果

「亮度」是不透明部分的平均亮度（0 到 255）。目標是 **60 以上**，敵人的子彈要 **150 以上**。

### 一定要重做

| 檔名 | 亮度 | 問題 | 怎麼改 |
|---|---|---|---|
| `shot.png` | 18 | 一張暗青色的牌，飛過來時幾乎看不到。這是玩家要閃的東西，必須是全畫面最亮的 | 整張牌用亮青色填滿並發光 |
| `shot_ultimate.png` | 22 | 三張黑色的牌，只有細細的青邊 | 同上，三張牌都要亮青色填滿 |
| `coin.png` | 21 | 黑色的圓配紅色菱形，看不出是金幣 | 整顆填金色 |
| `boss.png` | 14 | ① 太暗 ② 轉輪窗口太大、太低：現在中心在由上往下 48%，大小約 480 × 336；遊戲的轉輪是畫在 34% 的位置、300 × 300 大 | 窗口縮小、往上移，見下面的版面圖 |
| `boss_777.png` | 13 | 777 是暗灰青色，開出大招的瞬間不夠醒目 | 三個 7 用亮青色發光 |
| `cover_0.png` ～ `cover_3.png` | 11–19 | ① 四張不像同一個東西：0 是黑紅色的扁桌子，1 是藍色八角形，2 是一堆碎石，3 是碎片 ② 0 太扁（只佔圖高一半），擋不住蹲著的主角 ③ 1 用了藍色，不在配色裡 | 四張一起產：同一張翻倒的桌子，越來越破 |
| `rusher.png` | 11 | 太暗（形狀很好，骰子機器人一眼看得出來） | 只加亮 |
| `rifleman.png` | 13 | ① 太暗 ② 出牌的手在圖高 57% 的地方；遊戲的瞄準線和牌是從**圖寬 78%、圖高 24%**（從左下角算）出來的，現在會從大腿旁邊冒出來 | 加亮，手放低到大腿旁邊 |
| `shield.png` | 21 | 太暗。胸口已經畫了一張牌，舉盾時會和 `shield_plate.png` 疊在一起變成兩張 | 加亮，胸口的牌拿掉，改成雙手往前伸、手上是空的 |
| 七張 `icon_*.png` | 8–31 | 都是暗色的塊配細邊，放在暗色的牌面上看不清楚。`icon_pierce` 是紫色（不在配色裡）；`icon_repair` 看起來像帽子，和 `icon_heal` 分不出來 | 全部改成金色實心圖案，見下面 |

### 可以留著，有空再加亮

| 檔名 | 亮度 | 說明 |
|---|---|---|
| `boss_reels.png` | 29 | 轉動中的轉輪，紅黃色夠醒目。Boss 窗口改小後它會剛好填滿 |
| `boss_shutter.png` | 23 | 形狀可以。底色是深藍，建議改成深酒紅，配色才一致 |
| `shield_plate.png` | 18 | 紅色牌面看得清楚，可以留 |
| `card_back.png`、`card_front.png` | 12、16 | 選牌時後面有壓暗，夠用。`card_front` 中間是空的，字會寫在上面，這樣是對的 |
| `background.png`、`background_portrait.png` | — | 畫面很好，不用重畫。交界位置由遊戲自動對齊 |

---

## 三、重做用的提示詞

每一張都是：`docs/assets.md` 的 STYLE 段 ＋ 下面這張圖的描述 ＋ 第一節的 BRIGHTNESS 段。

### 敵人的子彈（最重要）

| 檔名 | 比例 | 提示詞 |
|---|---|---|
| `shot.png` | 1 : 1 | `A single playing card flying toward the camera, tilted about 20 degrees, centered, taking up about half of the canvas. The whole card is FILLED with bright glowing cold cyan (#4FE3FF) with a near-white (#E8FDFF) center and a soft cyan glow around it. A small dark diamond pip in the middle. No black fill anywhere. It must be the brightest object in the game.` |
| `shot_ultimate.png` | 1 : 1 | `Three playing cards fanned out, flying toward the camera, centered, filling most of the canvas. All three cards are FILLED with bright glowing cold cyan (#4FE3FF) with near-white (#E8FDFF) highlights and a strong cyan glow. Small dark spade pips. No black fill anywhere.` |
| `boss_777.png` | 1 : 1 | `Three slot machine reels side by side in a rounded window with a gold rim, stopped, each showing a big bold number 7. The sevens are bright glowing cold cyan (#4FE3FF) with near-white cores, on dark wine-red reels. The window fills the canvas. (The numbers are intended.)` |

### Boss

版面（1200 × 1020）：

```
┌──────────────────────────────┐ 0%
│          皇冠（矮一點）        │
│      ┌────────────┐          │ 22%
│      │ 轉輪窗口     │ ← 中心在由上往下 34%（第 350 列）、左右置中
│      │ 300 × 240  │   寬是整張圖的 25%，高是 24%
│      └────────────┘          │ 46%
│                         ●拉桿 │
│     機台下半部、裝飾燈         │
│ ▣ 出幣口（左下，圖寬 12%、圖高 15%）
└──────────────────────────────┘ 100%
```

| 檔名 | 比例 | 提示詞 |
|---|---|---|
| `boss.png` | 20 : 17 | `A giant menacing slot machine boss facing the camera, wide heavy body, a LOW crown on top (the crown takes no more than 15% of the canvas height), a lever arm on the right side, and a coin tray at the bottom left corner. In the UPPER part of the body there is one SMALL empty dark reel window: it is only one quarter of the canvas wide and one quarter of the canvas tall, horizontally centered, and its center is at 34% from the top of the canvas — clearly above the middle. The window is completely empty and dark with a gold rim (the reels are drawn separately). Below the window, the lower half of the machine has rows of bright gold and red marquee lights. The machine fills the canvas.` |

### 掩體（四張一起產，要是同一張桌子）

| 檔名 | 比例 | 提示詞 |
|---|---|---|
| `cover_0.png` | 67 : 20 | `A casino card table flipped over onto its side, used as a barricade. We see the round table top standing upright on its edge, facing the camera like a wide low wall: a wide rounded rectangle that FILLS the canvas from the bottom edge up to 90% of the height and 90% of the width. Wine-red felt (#8A1E3C) with a thick bright gold rim all around, two table legs sticking out behind the top corners. Intact, no damage. Flat bottom edge resting on the bottom of the canvas.` |
| `cover_1.png` | 67 : 20 | `The SAME flipped casino table barricade as the reference, same shape, same size, same colors, same position. Now lightly damaged: three bullet holes and two long cracks in the felt, one chip missing from the gold rim.` |
| `cover_2.png` | 67 : 20 | `The SAME flipped casino table barricade, same colors and position. Now heavily damaged: a large chunk broken off the top right corner, the top edge jagged, many cracks and holes, the gold rim bent and missing in places. About two thirds of the original height remains.` |
| `cover_3.png` | 67 : 20 | `The SAME casino table, now destroyed: only a low pile of broken wine-red felt boards and bent gold rim pieces lying along the bottom of the canvas, no higher than 30% of the canvas height. Same colors as before.` |

產 `cover_1` ～ `cover_3` 時把 `cover_0` 當參考圖給 AI，形狀和顏色才會一致。

### 敵人

| 檔名 | 比例 | 提示詞 |
|---|---|---|
| `rusher.png` | 21 : 19 | `A dice robot charging at the camera: its body is one big die with rounded corners showing three large pips, on four short crab-like legs with claws. The die body is dark charcoal-wine with a thick bright gold rim light on its top and left edges; the pips are big, bright glowing wine-red (#FF3B5C). Fills the canvas.` |
| `rifleman.png` | 5 : 6 | `A tall slim card-dealer robot facing the camera: tapered torso in a tailcoat, round head with a flat dealer visor and one bright glowing red eye slit, a bright red bow tie. Its arm on the RIGHT side of the canvas hangs LOW beside its thigh, and the hand holding a single playing card is at 78% from the left edge and 24% from the BOTTOM edge of the canvas — below the hip, not at chest height. Body dark charcoal-wine with a thick bright gold rim light along the head, shoulders and the whole left side. Torso centered.` |
| `shield.png` | 21 : 20 | `A stocky playing-card guard robot facing the camera, square armored body, small round head with one bright glowing red eye slit, thick legs. Both arms reach forward with EMPTY hands, as if holding something that is not drawn. NO card and no emblem on the chest. Body dark charcoal-wine with a thick bright gold rim light on the head, shoulders and left side, and bright gold shoulder plates. Centered.` |

### 金幣和圖示

| 檔名 | 比例 | 提示詞 |
|---|---|---|
| `coin.png` | 1 : 1 | `A single casino coin seen flat from the front, a perfect circle that fills the canvas. SOLID bright gold (#FFD36A) all over, a darker gold (#B8862B) ring near the edge, a cream highlight (#FFF1C9) on the upper left, a simple diamond shape embossed in the middle. No black, no red.` |
| `icon_damage.png` | 1 : 1 | `Icon: one large rifle bullet standing upright, pointing up. SOLID bright gold (#FFD36A) with a cream highlight on the left side and a wine-red band near the base. Centered, fills 80% of the canvas height.` |
| `icon_fireRate.png` | 1 : 1 | `Icon: three rifle bullets standing side by side, the middle one taller, with three short speed lines to the left. SOLID bright gold with cream highlights. Centered.` |
| `icon_magazine.png` | 1 : 1 | `Icon: one curved rifle magazine seen from the side, with two bullets visible at the open top. The magazine body is SOLID bright gold with a cream highlight, the bullets wine-red. Centered.` |
| `icon_reload.png` | 1 : 1 | `Icon: two thick curved arrows forming a circle (a reload symbol). SOLID bright gold with cream highlights. Centered.` |
| `icon_pierce.png` | 1 : 1 | `Icon: one arrow flying to the right, passing straight through three thin upright plates. The arrow is SOLID bright gold, the plates wine-red (#C0284E). No purple, no blue. Centered.` |
| `icon_repair.png` | 1 : 1 | `Icon: a wrench crossed over a small round casino table. The wrench is SOLID bright gold, the table top wine-red with a gold rim. It must NOT look like a hat or a medical symbol. Centered.` |
| `icon_heal.png` | 1 : 1 | `Icon: a heart shape with a plus sign cut into its middle. The heart is SOLID bright wine-red (#E0305A) with a gold rim, the plus sign bright cream. Centered.` |

---

## 四、主角的圖（你的素材，我沒有動，只列出看到的）

| 檔名 | 亮度 | 看到的情況 |
|---|---|---|
| `peek.png` | 21 | 探頭時是站在暗色地板上的暗色剪影，只有一點紅色輪廓，不太容易看到主角在哪 |
| `muzzle_flash.png` | 20 | 槍口火光是暗紫紅色。火光通常是全畫面最亮的東西（亮黃到白），現在開槍時看不出有火光 |
| `shell.png` | 22 | 彈殼是暗色，彈出來看不到。建議金色 |
| `gun.png`、`magazine.png`、`upper_arm.png`、`forearm.png` | 6–18 | 換彈動作的零件都偏暗，在暗背景上看不清楚彈匣在手上轉 |
| `duck.png` | 27 | 蹲著的這張最清楚，可以當其他幾張的亮度參考 |

---

## 五、背景的交界：不用重畫

敵人是從牆和地板的交界走出來的。你的 `background.png` 交界在由上往下 63%（遊戲要的是 27%），`background_portrait.png` 在 33%（要的是 25%）。

遊戲現在會自己處理：從交界把圖切成牆和地板兩塊，牆太高就裁掉上面、地板拉長到畫面底。交界的位置寫在 `Assets/StreamingAssets/Themes/casino/theme.json`：

```json
{
  "horizon": 0.628,
  "horizonPortrait": 0.33
}
```

換了背景圖之後重跑這行，它會量出新的交界並改好這個檔：

```bash
python3 Tools/theme_check.py --write
```

代價：橫式那張的牆有一大半被裁掉了（上面的菱形和金磚裝飾看不到），地板被拉長兩倍。如果想讓整面牆都露出來，重產時把交界放在由上往下 27% 附近（直式 25%），裁掉的就會很少。
