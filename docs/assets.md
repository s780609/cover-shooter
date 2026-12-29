# 素材清單

遊戲裡所有可以用 PNG 換掉的圖。主題是「失控的霓虹賭場」。**畫風全部向主角看齊：日系動畫賽璐璐風**，有清楚的深色輪廓線、兩階明暗（一塊底色加一塊陰影），不要全黑的剪影。配色以酒紅、金、奶油色為主，敵人身上用冷青色點綴，和酒紅的主角、地板分開。

- **主角**的圖放在 `Assets/StreamingAssets/Characters/bunny/`，遊戲現在就會讀。
- **主角以外**的圖放在 `Assets/StreamingAssets/Themes/casino/`。

缺哪一張，遊戲就用程式畫的圖代替，所以可以一張一張慢慢補。

這兩個資料夾裡的圖不會打包進遊戲，開場時才下載。只換圖的時候不用重新建置，推上去一兩分鐘就上線。

## 共通規則

- 一律 PNG、背景透明（只有背景圖不透明）。
- **黑色不能被去背去掉。** 這個主題大部分是黑色，去背工具很容易把黑色當成背景一起清掉（上一版的槍和外套就是這樣破洞的）。產生圖的時候用亮綠色或洋紅色當底色再去背，或直接輸出帶透明度的 PNG；去背後放在白底上檢查，黑色的地方要完整。
- 光從**畫面上方**來：亮面在上、陰影在下，同一批圖方向一致，放在一起才不會怪。
- **不要太暗**：角色和敵人的主色用中等亮度（放在黑底上一眼看得出形狀和顏色）。大片純黑只用在輪廓線和很小的細節。
- 主角的 `peek`、`duck` 和零件要是**同一個人、同一種上色方式**：產生時把已經滿意的那張當參考圖一起給 AI。
- 表裡的「大小」是遊戲單位，整個畫面寬 16、高 9。遊戲只看圖的**高度**來決定大小，寬度照圖的比例走，所以像素可以比建議的大或小，只要比例一樣。
- 「建議像素」是每單位 200 像素。最長邊不要超過 4096。
- 檔名要完全照表，大小寫也要一樣。資料夾裡不能有表以外的檔案，測試會擋下來。
- 圖上不要有文字和數字（生命、彈數、名稱都是遊戲自己寫的），`boss_777.png` 的 7 例外。

## 主角（`Characters/bunny/`）

整個身體的圖。同一個名稱 PNG 或 GIF 擇一。

| 檔名 | 內容 | 大小 | 建議像素 | 對位 |
|---|---|---|---|---|
| `peek.png` | 探頭射擊：背對鏡頭站著。**不能省略** | 高 3.3 | 約 600 × 1320 | 腳貼圖的底邊，人站在左右正中間 |
| `duck.png` | 縮回掩體：側身蹲著 | 和 `peek` 同樣的人物比例 | 約 600 × 900 | 同上 |
| `reload.gif` | 換彈的整段動畫（可省略；省略時由程式擺手臂、槍和彈匣） | 同上 | 同 `duck` | 同上 |

分開的零件，只能 PNG，都可以省略。和身體用同樣的比例畫（同樣大的人，像素一樣大）。

| 檔名 | 內容 | 畫的方向 | 對位點 |
|---|---|---|---|
| `gun.png` | 金色衝鋒槍，不含彈匣。探頭時跟著準星轉 | 槍口朝上 | 握把 |
| `magazine.png` | 彈匣。換彈時會在手上轉一圈 | 插進槍的那一端朝上 | 彈匣中心 |
| `upper_arm.png` | 拿槍那隻手的上臂 | 垂直朝下 | 肩膀（圖的上端） |
| `forearm.png` | 同一隻手的前臂和手掌（長手套） | 垂直朝下 | 手肘（圖的上端） |
| `muzzle_flash.png` | 槍口火光（新增） | 火焰朝上噴 | 圖的底邊中央，就是槍口 |
| `shell.png` | 彈殼（新增），射擊時從槍身彈出來 | 直立 | 圖的中心 |

- `muzzle_flash.png` 建議 280 × 240（高 1.2），`shell.png` 建議 24 × 48（高 0.24）。
- 火光和彈殼沒放時，遊戲用內建的金色版本。
- 探頭的 `peek.png` 如果**沒有畫**拿槍的那隻手，在 `character.json` 加上 `"aimArm": true`，遊戲會用 `upper_arm.png` 和 `forearm.png` 把手接到槍上，手會跟著槍一起動，射擊動作比較好看。
- 手臂、槍、彈匣的位置對不上時，在同一個資料夾的 `character.json` 微調，欄位說明在 README 的「換角色」。

## 場景（`Themes/casino/`）

| 檔名 | 內容 | 大小 | 建議像素 | 對位和注意事項 |
|---|---|---|---|---|
| `background.png` | 橫式背景：賭場大廳。不透明 | 16 × 9 | 1920 × 1080 | 地板和牆的交界在**由上往下 27%**（1080 高的第 288 列）。敵人從交界線走向畫面下方，地板要暗、花紋要淡。四邊各留 4% 不要放重點，畫面震動時會被切掉。不要畫角色和掩體 |
| `background_portrait.png` | 直式背景，手機直立時用。不透明 | 9 × 16 | 1080 × 1920 | 交界在**由上往下 25%**（第 480 列）。其他同上 |
| `cover_0.png` | 掩體，完整：翻倒的賭桌，桌面背面朝鏡頭 | 寬 6.7、高 2.0 | 1340 × 400 | 四張同樣尺寸、同樣位置。底邊貼地，左右置中。桌子要填滿整張圖的高度，主角蹲下時要能完全擋住 |
| `cover_1.png` | 掩體，受損（剩 33%～66%）：彈孔、裂痕 | 同上 | 同上 | 同上 |
| `cover_2.png` | 掩體，殘破（剩不到 33%）：缺角、上緣被打掉幾塊 | 同上 | 同上 | 同上 |
| `cover_3.png` | 掩體，全毀：只剩貼地的碎片 | 同上 | 同上 | 碎片高度不要超過圖高的 30% |

交界不用畫得很準：`theme.json`（同一個資料夾）寫著你的圖交界在由上往下幾成，遊戲會把它對到敵人走出來的位置。換了背景後執行 `python3 Tools/theme_check.py --write` 會自動量好寫進去。交界離上面寫的位置越遠，牆被裁掉、地板被拉長得越多。

## 敵人（`Themes/casino/`）

敵人越遠畫得越小（最遠是 0.4 倍）。命中判定是以**圖的正中心**為圓心的圓，所以身體的主要部分要畫在圖的正中間；手腳、帽子可以超出圓。受擊閃白由遊戲自己做，不用另外畫。

| 檔名 | 內容 | 大小 | 建議像素 | 對位和注意事項 |
|---|---|---|---|---|
| `rusher.png` | 衝鋒兵：骰子機器人，衝過來貼身打 | 高 1.9 | 420 × 380 | 命中圓直徑 1.4（280 像素），骰子本體要蓋滿這個圓 |
| `rifleman.png` | 槍兵：發牌機器人，站在遠處射撲克牌 | 高 2.3 | 380 × 460 | 命中圓直徑 1.4（280 像素）。撲克牌從**圖寬 78%、圖高 24%**（從左下角算）的位置飛出來，出牌的手畫在那裡 |
| `shield.png` | 盾兵的身體：撲克牌衛兵，不含盾牌 | 高 2.0 | 420 × 400 | 命中圓直徑 1.4（280 像素）。放下盾牌時才打得到，胸口可以畫一個發光的弱點 |
| `shield_plate.png` | 盾兵舉著的大撲克牌 | 高 1.9 | 270 × 380 | 平常蓋在身體正中間偏下；放下時會縮小、轉 22 度，移到身體的左下方 |
| `boss.png` | Boss 的身體：巨大吃角子老虎機。轉輪的位置留一個暗的窗口 | 6.0 × 5.1 | 1200 × 1020 | 轉輪窗口的中心在**圖寬 50%、由上往下 34%**（第 350 列），窗口大小約 300 × 240 像素。一般攻擊從**圖寬 12%、圖高 15%**（左下）射出，可以畫成出幣口或發牌口 |
| `boss_shutter.png` | 平常蓋住轉輪的護蓋 | 1.5 × 1.5 | 300 × 300 | 圖的中心會對齊轉輪窗口的中心。蓋著的時候打不到弱點 |
| `boss_reels.png` | 蓄力時露出來、正在轉的轉輪。這就是弱點 | 1.5 × 1.5 | 300 × 300 | 同上。命中圓直徑 1.2（240 像素），在圖的正中間。畫成模糊轉動中的樣子，遊戲會讓它抖動和閃爍 |
| `boss_777.png` | 沒被打斷時停下來的轉輪：777 | 1.5 × 1.5 | 300 × 300 | 同上。放大招的瞬間出現 |

## 敵人的攻擊和特效（`Themes/casino/`）

| 檔名 | 內容 | 大小 | 建議像素 | 對位和注意事項 |
|---|---|---|---|---|
| `shot.png` | 飛過來的撲克牌，冷青色、帶光暈 | 依傷害 0.3～1.6 | 256 × 256 | 中心對位。牌畫在正中間，四周留空間給光暈。遊戲會讓它邊飛邊轉 |
| `shot_ultimate.png` | Boss 的 777 大招，冷青色 | 1.6 | 320 × 320 | 中心對位。省略時用 `shot.png` |
| `coin.png` | 金幣。打斷 Boss 時從轉輪噴出來 | 0.4 | 80 × 80 | 中心對位，正面朝鏡頭的圓形。遊戲會把它左右壓扁來做出翻面 |

瞄準線、蓄力圈、子彈軌跡、命中火花、慢動作、牌燒掉的效果都由程式畫，不需要圖。

## 強化卡（`Themes/casino/`）

三張牌選一張：先蓋著，選中的翻開，其他兩張燒掉。

| 檔名 | 內容 | 大小 | 建議像素 | 對位和注意事項 |
|---|---|---|---|---|
| `card_back.png` | 牌背 | 4.1 × 4.8 | 820 × 960 | 三張牌用同一張牌背。牌先蓋著發下來再依序翻開；選中的那張會轉一圈，中途看得到牌背 |
| `card_front.png` | 牌面的底圖，中間留空 | 4.1 × 4.8 | 820 × 960 | 遊戲會在**上半部中央**放圖示（380 × 380 像素，中心在由上往下 30%），**下半部**寫名稱和說明（由上往下 55%～85%）。這兩塊要留深色的素面 |
| `icon_damage.png` | 圖示：傷害提高 | 1.9 × 1.9 | 380 × 380 | 中心對位 |
| `icon_fireRate.png` | 圖示：射速提高 | 同上 | 同上 | 同上 |
| `icon_magazine.png` | 圖示：彈匣加大 | 同上 | 同上 | 同上 |
| `icon_reload.png` | 圖示：換彈加快 | 同上 | 同上 | 同上 |
| `icon_pierce.png` | 圖示：子彈穿透 | 同上 | 同上 | 同上 |
| `icon_repair.png` | 圖示：修補掩體 | 同上 | 同上 | 同上 |
| `icon_heal.png` | 圖示：回復生命 | 同上 | 同上 | 同上 |

## 給生成式 AI 的說明

用法：每產生一張圖，先貼「共同說明」，再貼那張圖自己的一段。提示詞用英文寫，大部分的工具都看得懂；想改內容直接改英文或在後面用中文補充都可以。

生成式 AI 通常做不出精準的像素尺寸和真正的透明背景，所以說明裡要求的是**長寬比**和**純綠色底**。產生後再去背、縮到表裡的建議像素就好。

### 共同說明（每次都貼）

```text
You are making a 2D game sprite for a cover-shooter game set in a neon casino that has gone out of control.

STYLE
- Japanese anime cel-shaded illustration, the same style as the attached reference character.
- Clean dark outlines of even weight around every shape. Flat colors with exactly two tones per material: a base color and one darker shadow shape. A few small cream highlights. No gradients, no painterly texture, no photorealism, no 3D render look.
- Light comes from above: lit surfaces on top, shadow shapes underneath.
- MID-BRIGHT colors: the subject must be clearly readable on a black background. Pure black is only for outlines and tiny details, never for large areas.
- Palette: wine red (#A3193F, shadow #6B0F2A), gold (#F2C14E, shadow #B8862B), cream (#FFF1C9), dark plum for dark parts (#3A2A44, never pure black).
- Enemies and robots also use cold cyan (#4FE3FF) for eyes, lights and energy parts, and steel blue-grey (#6E7A99, shadow #474F6B) for metal bodies, so they stand apart from the wine-red heroine.
- Mood: stylish, sleek, confident, slightly menacing. Simple readable shapes, readable at small size.
- No text, no letters, no numbers, no logos, no watermark, no UI, no frame or border.

OUTPUT
- One single object, centered, filling about 90% of the canvas, nothing cropped.
- Background: one flat solid pure green (#00FF00), completely uniform. No floor, no cast shadow, no glow spilling onto the background, no vignette.
- The subject itself must contain no green.
- Orthographic view, no perspective distortion, no camera tilt.
```

### 背景用的共同說明（只有兩張背景圖，用這段取代上面的 OUTPUT）

```text
OUTPUT
- A full scene that fills the whole canvas edge to edge, fully opaque. No characters, no creatures, no furniture in the foreground.
- Anime background painting style, but calmer than the characters: low saturation, soft and slightly blurred, darker than the characters so they pop in front of it. Not pure black: the floor is a dark wine-plum (#2A1420) and the wall a dark blue-plum (#1C1830).
- Keep the outer 4% of the image free of important detail.
```

### 每張圖各自的說明

主角（身體用你自己的圖；下面只列零件。產生零件時把主角的圖當參考圖一起給 AI）：

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `gun.png` | 1 : 2 直式 | `A gold submachine gun seen from the side, rotated so the muzzle points straight UP and the grip is at the bottom. No magazine inserted. Gold body with a darker gold shadow tone, dark plum grip, clean outlines.` |
| `magazine.png` | 1 : 2.5 直式 | `A straight box magazine for a submachine gun, gold, standing upright with the end that goes into the gun at the TOP.` |
| `upper_arm.png` | 1 : 3 直式 | `A single upper arm in a wine-red tailcoat sleeve (same jacket as the reference character), hanging straight DOWN, shoulder at the top edge, elbow at the bottom edge. No hand, no body.` |
| `forearm.png` | 1 : 3 直式 | `A single forearm and hand in a long wine-red glove, hanging straight DOWN, elbow at the top edge, closed hand at the bottom. A thin gold band at the glove cuff. No body.` |
| `muzzle_flash.png` | 7 : 6 橫式 | `A stylized muzzle flash, a spiky starburst flame shooting straight UP from the bottom center of the canvas. Gold outer flame, cream-white core. Flat shapes, no smoke.` |
| `shell.png` | 1 : 2 直式 | `A single spent bullet casing, gold, standing upright, simple cylinder shape.` |

場景：

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `background.png` | 16 : 9 橫式 | `Interior of a huge dark casino hall, straight-on view. The line where the back wall meets the floor is at exactly 27% from the top. Above the line: a row of slot machines with softly glowing wine-red and gold screens, and neon signs made of simple shapes (diamonds, rings, bars) in gold and wine red on a dark blue-plum wall. Below the line: a dark wine-plum carpet with thin faint gold perspective lines converging toward the center of the wall line. Empty floor.` |
| `background_portrait.png` | 9 : 16 直式 | `Same scene as a tall portrait image: interior of a huge dark casino hall, straight-on view. The line where the back wall meets the floor is at exactly 25% from the top. Above: slot machines with softly glowing wine-red and gold screens and simple neon signs on a dark blue-plum wall. Below: a long dark wine-plum carpet with thin faint gold perspective lines converging toward the center of the wall line. Empty floor.` |
| `cover_0.png` | 10 : 3 橫式 | `A casino gambling table flipped over on its side and used as a barricade, seen from behind (we see the underside of the tabletop facing the camera). Wide low shape that fills the whole canvas width and height, flat bottom edge resting on the ground. Dark plum wood with a gold trim along the top edge, a wine-red felt panel inset, two gold diamond emblems. Intact, no damage.` |
| `cover_1.png` | 10 : 3 橫式 | `The same flipped gambling table barricade, same size and position, now damaged: several bullet holes and two long cracks, small chips missing from the top edge.` |
| `cover_2.png` | 10 : 3 橫式 | `The same flipped gambling table barricade, same size and position, now heavily broken: large chunks missing from the top edge so the top is jagged, deep cracks, felt panel torn.` |
| `cover_3.png` | 10 : 3 橫式 | `The remains of the same gambling table after it is destroyed: only a few low splintered pieces and debris lying along the bottom edge of the canvas, nothing taller than 30% of the canvas height. The upper 70% of the canvas is empty background.` |

敵人：

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `rusher.png` | 11 : 10 | `A small aggressive robot whose body is one big die (a rounded cream-white cube with three glowing cyan pips), facing the camera, with thin steel blue-grey arms and legs, leaning forward as if charging. The die body is in the exact center and takes up about 70% of the canvas height.` |
| `rifleman.png` | 5 : 6 直式 | `A tall slim card-dealer robot facing the camera: tapered torso, steel blue-grey body, round head with a flat dealer visor and one glowing cyan eye slit, small gold bow tie. Its hand on the lower RIGHT side of the canvas is held out low, about to throw a playing card toward the camera. Torso centered in the canvas.` |
| `shield.png` | 21 : 20 | `A stocky playing-card soldier robot facing the camera, standing with arms at its sides and NO shield. Rectangular cream-white body like a thick playing card with steel blue-grey limbs and a small glowing cyan diamond on its chest, small round head, short legs. Body centered in the canvas.` |
| `shield_plate.png` | 7 : 10 直式 | `A single giant playing card used as a riot shield, upright, facing the camera. Cream-white card with a gold rim, a steel blue-grey inner panel and one large gold diamond symbol in the middle. No numbers or letters.` |
| `boss.png` | 20 : 17 橫式 | `A giant menacing slot machine boss facing the camera, wide heavy body with a crown-like top and a lever arm on the right side. In the upper middle there is an EMPTY dark rectangular reel window: its center is at 50% from the left and 34% from the top, and it is about one quarter of the canvas width wide and one quarter of the canvas height tall. In the lower LEFT corner there is a coin chute pointing toward the camera. Gold trim, steel blue-grey body with dark plum panels, glowing cyan lights.` |
| `boss_shutter.png` | 1 : 1 | `A heavy armored metal shutter plate that covers a slot machine's reel window, rounded rectangle, steel blue-grey with gold rim and rivets, a cyan diamond emblem in the middle. Fills the canvas.` |
| `boss_reels.png` | 1 : 1 | `Three slot machine reels side by side, spinning fast with vertical motion blur so the symbols are unreadable streaks of gold and wine red, glowing brightly, inside a rounded rectangle window. Fills the canvas.` |
| `boss_777.png` | 1 : 1 | `Three slot machine reels side by side, stopped, each showing a bold number 7. The sevens are glowing cold cyan (#4FE3FF) on dark plum reels, in a rounded rectangle window with a gold rim. Fills the canvas. (Numbers are allowed in this image only.)` |

敵人的攻擊和特效：

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `shot.png` | 1 : 1 | `A single playing card flying toward the camera, tilted about 25 degrees, solid glowing cold cyan (#4FE3FF) with a soft cyan halo around it. No symbols on the card. The card takes up about 45% of the canvas, centered.` |
| `shot_ultimate.png` | 1 : 1 | `A burst of three glowing cold cyan (#4FE3FF) playing cards fanned out and flying toward the camera, with a strong cyan halo. Centered, takes up about 70% of the canvas.` |
| `coin.png` | 1 : 1 | `A single casino coin seen flat from the front, a perfect circle, bright gold with a darker gold shadow on the lower half and a simple diamond shape embossed in the middle. Fills the canvas.` |

強化卡：

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `card_back.png` | 41 : 48 直式 | `The back of a luxurious playing card, upright rounded rectangle that fills the canvas. Wine red with a thin gold border and a symmetrical gold geometric diamond pattern.` |
| `card_front.png` | 41 : 48 直式 | `The blank front of a luxurious playing card, upright rounded rectangle that fills the canvas. Plain dark plum face with a thin gold border and small gold corner ornaments. The whole middle area is left empty and plain.` |
| `icon_damage.png` | 1 : 1 | `Icon: one large bullet pointing up. Bright gold.` |
| `icon_fireRate.png` | 1 : 1 | `Icon: three bullets side by side pointing up. Bright gold.` |
| `icon_magazine.png` | 1 : 1 | `Icon: a gun magazine with three bullets visible, upright. Gold and wine red.` |
| `icon_reload.png` | 1 : 1 | `Icon: two curved arrows forming a circle (reload symbol). Bright gold.` |
| `icon_pierce.png` | 1 : 1 | `Icon: a gold arrow flying to the right through two thin vertical plates.` |
| `icon_repair.png` | 1 : 1 | `Icon: a small flipped gambling table barricade with a gold plus sign on it.` |
| `icon_heal.png` | 1 : 1 | `Icon: a wine-red heart with a gold plus sign in the middle.` |

圖示的提示詞前面都可以再加一句：`Simple flat game icon, one object, centered, very readable at small size.`

### 產生後要做的事

1. 去背：把純綠色去掉，存成帶透明度的 PNG。背景圖不用去背。
2. 檢查：放在白底上看，黑色的部分沒有被挖掉，邊緣沒有殘留綠邊。
3. 裁切和縮放：照表裡的「對位」把東西擺好（例如敵人的身體在正中間、掩體貼底邊），縮到建議像素。
4. 檔名照表，放進對應的資料夾。
