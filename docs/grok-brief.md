# 給 Grok 的產圖說明：失控賭場（全部重產）

這份文件請整份貼給 Grok。我會附上一張**主角的參考圖**，所有圖都要和它同一種畫風。

## 請你這樣做

1. 一次只產生**一張圖**。我會說檔名（例如「產生 `rusher.png`」），你照下面那一列的長寬比和提示詞產生。
2. 每張圖都要遵守「畫風」和「輸出」兩段共同規則；只有兩張背景圖改用「背景的輸出規則」。
3. 圖上不要有文字、數字、浮水印（只有 `boss_777.png` 可以有 7）。
4. 不要自己加地板、陰影、光暈或外框。

## 畫風和輸出（每張圖都適用）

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

## 背景的輸出規則（只有 `background.png` 和 `background_portrait.png`，取代上面的 OUTPUT）

```text
OUTPUT
- A full scene that fills the whole canvas edge to edge, fully opaque. No characters, no creatures, no furniture in the foreground.
- Anime background painting style, but calmer than the characters: low saturation, soft and slightly blurred, darker than the characters so they pop in front of it. Not pure black: the floor is a dark wine-plum (#2A1420) and the wall a dark blue-plum (#1C1830).
- Keep the outer 4% of the image free of important detail.
```

## 要產生的圖

### 主角的身體

探頭和蹲姿要是**同一個人**：同樣的髮色、外套顏色和上色方式。先產一張滿意的，產另一張時把它當參考圖。

換彈時會動的那隻手是另外兩張圖（`upper_arm.png`、`forearm.png`）接上去的，所以蹲姿**只能畫一隻手**，不然會變三隻手。

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `peek.png` | 5 : 11 直式 | `The same character as the reference image, same hair color, same outfit, same colors and same cel-shaded style, full body, seen directly from behind, standing straight with feet together. Both arms are held in front of her body so the hands and forearms are hidden by her torso. No weapon. Feet at the bottom edge of the canvas, character centered.` |
| `duck.png` | 2 : 3 直式 | `The same character as the reference image, same outfit, same colors and same cel-shaded style, crouching low on one knee as if hiding behind cover, facing the camera, full body, no weapon. IMPORTANT: only ONE arm is visible. The arm on the viewer's RIGHT side is completely hidden behind her torso (not drawn at all, no hand, no sleeve visible on that side). The other arm rests on her knee. Feet at the bottom edge of the canvas, character centered.` |

### 主角的零件

產生時附上主角的參考圖。

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `gun.png` | 1 : 2 直式 | `A gold submachine gun seen from the side, rotated so the muzzle points straight UP and the grip is at the bottom. No magazine inserted. Gold body with a darker gold shadow tone, dark plum grip, clean outlines.` |
| `magazine.png` | 1 : 2.5 直式 | `A straight box magazine for a submachine gun, gold, standing upright with the end that goes into the gun at the TOP.` |
| `upper_arm.png` | 1 : 3 直式 | `A single upper arm only, in the same red jacket sleeve as the reference character, same cel-shaded style, hanging straight DOWN: shoulder at the very top edge, elbow at the very bottom edge. No hand, no forearm, no body.` |
| `forearm.png` | 1 : 3 直式 | `A single forearm and hand only, same character and style as the reference: red jacket sleeve with a cream cuff and a white glove, hanging straight DOWN: elbow at the very top edge, relaxed closed hand at the very bottom. No upper arm, no body.` |
| `muzzle_flash.png` | 7 : 6 橫式 | `A stylized muzzle flash, a spiky starburst flame shooting straight UP from the bottom center of the canvas. Gold outer flame, cream-white core. Flat shapes, no smoke.` |
| `shell.png` | 1 : 2 直式 | `A single spent bullet casing, gold, standing upright, simple cylinder shape.` |

### 場景

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `background.png` | 16 : 9 橫式 | `Interior of a huge dark casino hall, straight-on view. The line where the back wall meets the floor is at exactly 27% from the top. Above the line: a row of slot machines with softly glowing wine-red and gold screens, and neon signs made of simple shapes (diamonds, rings, bars) in gold and wine red on a dark blue-plum wall. Below the line: a dark wine-plum carpet with thin faint gold perspective lines converging toward the center of the wall line. Empty floor.` |
| `background_portrait.png` | 9 : 16 直式 | `Same scene as a tall portrait image: interior of a huge dark casino hall, straight-on view. The line where the back wall meets the floor is at exactly 25% from the top. Above: slot machines with softly glowing wine-red and gold screens and simple neon signs on a dark blue-plum wall. Below: a long dark wine-plum carpet with thin faint gold perspective lines converging toward the center of the wall line. Empty floor.` |
| `cover_0.png` | 10 : 3 橫式 | `A casino gambling table flipped over on its side and used as a barricade, seen from behind (we see the underside of the tabletop facing the camera). Wide low shape that fills the whole canvas width and height, flat bottom edge resting on the ground. Dark plum wood with a gold trim along the top edge, a wine-red felt panel inset, two gold diamond emblems. Intact, no damage.` |
| `cover_1.png` | 10 : 3 橫式 | `The same flipped gambling table barricade, same size and position, now damaged: several bullet holes and two long cracks, small chips missing from the top edge.` |
| `cover_2.png` | 10 : 3 橫式 | `The same flipped gambling table barricade, same size and position, now heavily broken: large chunks missing from the top edge so the top is jagged, deep cracks, felt panel torn.` |
| `cover_3.png` | 10 : 3 橫式 | `The remains of the same gambling table after it is destroyed: only a few low splintered pieces and debris lying along the bottom edge of the canvas, nothing taller than 30% of the canvas height. The upper 70% of the canvas is empty background.` |

### 敵人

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

### 敵人的攻擊和特效

| 檔名 | 長寬比 | 提示詞 |
|---|---|---|
| `shot.png` | 1 : 1 | `A single playing card flying toward the camera, tilted about 25 degrees, solid glowing cold cyan (#4FE3FF) with a soft cyan halo around it. No symbols on the card. The card takes up about 45% of the canvas, centered.` |
| `shot_ultimate.png` | 1 : 1 | `A burst of three glowing cold cyan (#4FE3FF) playing cards fanned out and flying toward the camera, with a strong cyan halo. Centered, takes up about 70% of the canvas.` |
| `coin.png` | 1 : 1 | `A single casino coin seen flat from the front, a perfect circle, bright gold with a darker gold shadow on the lower half and a simple diamond shape embossed in the middle. Fills the canvas.` |

### 強化卡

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

## 產生後我會做的事（不用 Grok 做）

- 把純綠色底去掉，存成透明背景的 PNG；背景圖不去背。
- 縮放到遊戲需要的像素大小。
