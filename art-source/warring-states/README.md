# 戰國兵種 3D 模型（Blender 腳本）

照設定圖用 Blender 腳本建出來的寫實比例模型，含骨架、蒙皮、動作和烘好的貼圖。每個兵種的身體、臉、武器是分開的組件，組成部隊時可以各自替換；所有步兵共用同一副 36 根骨頭的骨架，所以臉、劍、動作可以互換。只是原始檔備份，不會包進遊戲。

| 兵種 | 主檔 | 建模腳本 | 設定圖 |
|---|---|---|---|
| 魏武卒（重裝步兵） | `wei_wuzu.glb` | `build_wei_wuzu.py` | — |
| 戟兵（皮甲） | `ji_bing.glb` | `build_ji_bing.py` | `refs/ji_bing.jpg` |
| 戰馬（駕車的服馬） | `horse.glb` | `build_horse.py` | `refs/horse.jpg` |

**魏武卒**

![魏武卒三視圖](previews/wei_wuzu_three_view.jpg)
![三種臉](previews/faces.jpg)
![動作](previews/wei_wuzu_actions.jpg)
![特寫](previews/wei_wuzu_closeup.jpg)

**戟兵**（三視圖、揮戟、蹲下；右邊兩張換了 `Head_B`、`Head_C`）

![戟兵](previews/ji_bing.jpg)

**戰馬**（三視圖、斜側、`Walk`、`Gallop`）

![戰馬](previews/horse.jpg)

## 檔案

| 檔案 | 內容 |
|---|---|
| `wei_wuzu.glb` | 魏武卒主檔：身體、盔甲、兜鍪、隨身裝備，加上預設的臉 `Head_A`；含骨架、蒙皮、全部動作和貼圖。**不含武器** |
| `ji_bing.glb` | 戟兵主檔：皮甲、皮冑、長袖袍、綁腿、劍鞘、乾糧袋，加上 `Head_A`；骨架和動作同上。**不含武器** |
| `heads/head_a.glb`、`head_b.glb`、`head_c.glb` | 三種臉，各自一個蒙皮網格（皮膚＋鬚眉＋眼）和自己的貼圖；所有步兵共用 |
| `weapons/ge_halberd.glb` | 戈，原點在握點，座標是 `prop.L` 骨頭的區域座標 |
| `weapons/ji_halberd.glb` | 戟（矛頭＋橫枝），座標是 `prop.R` 骨頭的區域座標 |
| `weapons/crossbow.glb` | 弩，原點在握點，座標是 `prop.R` 骨頭的區域座標 |
| `weapons/sword_sheathed.glb` | 插在鞘裡的劍，座標是 `scabbard` 骨頭的區域座標；所有步兵共用 |
| `weapons/sword.glb` | 拔出來的劍，握把中心在原點，劍身朝 +Y，可以直接掛到 `prop.L` / `prop.R` |
| `wei_wuzu.blend`、`ji_bing.blend` | Blender 5.3 檔，含程序化材質（Cycles）和 UV；三張臉和武器都在裡面，`Head_B`、`Head_C` 預設隱藏 |
| `horse.glb`、`horse.blend` | 戰馬：棗騮馬身、鬃尾、轡頭、鞍墊與挽具；25 根骨頭，動作 `Idle`、`Walk`（32 格循環）、`Gallop`（16 格循環）。`Reins` 是由銜拉到車衡的轡繩，單獨使用時可以關掉 |
| `horse_sdf.py`、`build_horse_organic.py`、`build_horse.py` | 馬身的隱式曲面（照設定圖側面輪廓放樣）→ 取網格存成 `organic/horse.npz` → 骨架、蒙皮、鬃尾、鞍轡、步態、烘貼圖 |
| `preview_horse.py` | 不經 Blender 直接把馬身算成素色圖，並疊上設定圖輪廓比對 |
| `soldier_core.py` | 共用核心：骨架、姿勢與動作、幾何工具、甲片、衣領、手、頭、劍、材質、展 UV、烘貼圖、匯出 |
| `build_wei_wuzu.py`、`build_ji_bing.py` | 各兵種自己的造型，建完後呼叫核心烘貼圖並輸出上面的檔 |
| `build_organic.py` | 用隱式曲面雕出三種頭型、手臂、握拳的手、靴、護臂，並把人像對位成臉部貼圖，存成 `organic/*.npz` 和 `organic/face_*.png` |
| `faces_src/faces.png` | 三張臉的人像來源圖 |
| `refs/` | 各兵種的設定圖 |
| `dims.py` | 共用的人體尺寸（肩、肘、腕、髖、膝、踝、頭、握點） |
| `sdf_tools.py` | 隱式曲面工具（基本形狀、平滑聯集、雜訊、marching cubes） |
| `preview_organic.py` | 單獨預覽 `organic/*.npz` |
| `render_views.py` | 算三視圖和姿勢預覽圖（`BLEND=ji_bing.blend` 或 `GLB=ji_bing.glb` 指定檔案） |

## 組件怎麼用

**臉**：三種臉都綁在同一副骨架上（骨頭名稱和主檔完全相同），頭和頸是蒙皮，轉頭時頸部不會裂開。臉的貼圖來自 `faces_src/faces.png` 的三張人像：用眼角、眉、鼻翼、嘴角、下巴等特徵點把人像對到頭模的正面，頭型也照各張人像調過。

| 組件 | 樣子 |
|---|---|
| `Head_A` | 年輕、鵝蛋臉、厚唇（人像左） |
| `Head_B` | 清瘦、顴骨高、短鬍渣，左頰一道疤（人像中） |
| `Head_C` | 方臉、闊嘴、較滄桑（人像右） |

眉毛和鬍渣都在貼圖上，沒有另外的立體鬚眉；眼球是立體的。

換臉的做法是把主檔裡的 `Head_A` 網格拿掉（或隱藏），再把 `heads/head_b.glb` 的網格綁到主檔的骨架上。在 Unity 裡就是把那張臉的 `SkinnedMeshRenderer` 的 `bones` 依名稱對到主檔的骨頭、`rootBone` 指到 `hips`。兜鍪是另一個物件（`Helmet`，掛在 `head` 骨頭上），三張臉共用。三張臉也可以直接裝到戟兵身上，做法相同。

**武器**：每把武器是一個不帶骨架的獨立網格，各有自己的貼圖。放到對應骨頭底下、位移和旋轉歸零就會對位：

| 武器 | 掛在 | 說明 |
|---|---|---|
| 戈 | `prop.L` | 魏武卒 `Stand_Ready`、`Strike_Ge` 的左手握法就是配這把 |
| 戟 | `prop.R` | 戟兵 `Stand_Ready`（右手拄戟）、`Strike_Ji` 配這把 |
| 弩 | `prop.R` | 魏武卒 `Stand_Ready` 的右手提弩 |
| 鞘中劍 | `scabbard` | 劍鞘本身留在主檔裡 |
| 拔出的劍 | `prop.L` 或 `prop.R` | 握把中心在原點 |

`prop.L` / `prop.R` 是手掌裡的握點骨頭，換別的武器也是掛在這兩根上。

## 結構

- 座標：Z 向上，角色面向 -Y，單位公尺。Rest pose 是 T-pose。身高約 1.73 m（不含盔）。匯出的 glb 依 glTF 慣例是 Y 向上（武器例外，見上）。
- 36 根骨頭。三角面數：魏武卒的身體和盔甲約 18 萬，戟兵約 20 萬，臉每張約 6.1 萬，戈 2,520、弩 2,172、劍 1,480。
- 硬質部位（甲、盔、箭箙、劍鞘）各自以 bone parent 綁在一根骨頭上。
- 皮膚、衣袖、褲、靴、臉共 20 個物件用 Armature 蒙皮；物件依肢段分開，但關節兩側共用同一圈頂點的權重，彎曲時不會裂開。
- 手臂：`UpperArm`、`Pauldron`（披膊）、`Forearm`（含護臂）、`Hand`、`Fingers`、`Thumb`，左右各一（`.L` / `.R`），對應骨頭 `upper_arm`、`pauldron`、`forearm`、`hand`、`fingers`、`thumb`。
- 腿：`Thigh`、`Tasset`（髀褌，跟著大腿動）、`Shin`、`Foot`，左右各一。
- 軀幹：`hips`、`spine`、`chest`、`neck`、`head`，另有 `plume`、`flap_front`、`flap_back`、`quiver`、`scabbard`、`bag` 可做次要擺動。

## 動作

| 動作 | 內容 | 影格 |
|---|---|---|
| `Idle` | 手放下的站姿（單一姿勢） | 1 |
| `Arms_Raise` | 舉手：手放下 → 側平舉 → 雙手高舉 | 1–24 |
| `Arms_Level` | 平舉手：手放下 → 側平舉 | 1–20 |
| `Arms_Front` | 平舉手：手放下 → 前平舉 | 1–20 |
| `Arms_Down` | 手放下：高舉 → 側平舉 → 放下 | 1–24 |
| `Crouch` | 蹲下：站姿 → 深蹲，腳掌貼地 | 1–24 |
| `Stand_Ready` | 設定圖的站姿：魏武卒持戈提弩，戟兵右手拄戟 | 1 |
| `Strike_Ge`（魏武卒）/ `Strike_Ji`（戟兵） | 單手揮戈 / 揮戟，示範用 | 1–32 |
| `TPose` | 綁定姿勢 | 1 |

手臂高舉時披膊只跟一半，不會插進兜鍪。蹲下時前後甲裙和髀褌會跟著大腿抬起。

## 貼圖

glb 裡的材質是烘好的貼圖，每組各有底色、ORM（G = 粗糙度、B = 金屬度）和切線空間法線三張 JPEG：

| 材質 | 尺寸 | 範圍 |
|---|---|---|
| `WeiWuzu_Body` | 2048 | 手臂、手、衣袖、褲、靴、腰帶 |
| `WeiWuzu_Armor` | 4096 | 胸甲、深衣的肩領、披膊、髀褌、前後甲裙、箭箙背帶 |
| `WeiWuzu_Gear` | 2048 | 兜鍪、盔纓、箭箙、劍鞘、乾糧袋 |
| `WeiWuzu_Head_A` / `_B` / `_C` | 2048 | 各一張臉 |
| `WeiWuzu_Ge`、`WeiWuzu_Crossbow` | 2048 | 戈、弩 |
| `WeiWuzu_Sword` | 1024 | 劍 |
| `JiBing_JiBody` | 2048 | 戟兵：手、袖、前臂纏布、褲、綁腿、鞋、腰帶 |
| `JiBing_JiArmor` | 4096 | 戟兵：皮甲、袍的肩領、披膊、裙甲 |
| `JiBing_JiGear` | 2048 | 戟兵：皮冑、劍鞘、乾糧袋 |
| `JiBing_Ji` | 2048 | 戟 |

`.blend` 保留原本的程序化材質（磨損、銅鏽、麻布織紋、漆面、縫隙陰影，臉則是人像貼圖），要改質感就改那裡再重烘。

## 重新產生

```bash
blender -b -P build_wei_wuzu.py
blender -b -P build_ji_bing.py      # 臉和劍的貼圖直接用 tex_cache/ 裡魏武卒烘好的, 所以要先跑過上面那支
```

沒有安裝 Blender 時，也可以用 Python 3.13 加 `pip install bpy==5.3.1` 直接跑這支腳本。烘貼圖用 CPU 大約要二十分鐘；環境變數 `BAKE_SPP` 調取樣數（預設 24），`NOBAKE=1` 只產生 `.blend` 不烘也不匯出。烘好的貼圖會存一份在 `tex_cache/`，只改了臉時可以用 `BAKE_ONLY=Head_A,Head_B,Head_C` 只重烘那幾組。

只有要改臉、手、靴等有機部位的造型時才需要重跑 `build_organic.py`，它另外需要 `scipy` 和 `scikit-image`。三種頭型的差異寫在檔案開頭的 `FACES` 參數表，人像上的特徵點座標寫在 `MARKS`；換一張人像或多加一張臉，就是加一組參數和特徵點：

```bash
python build_organic.py head hair arm hand boot bracer
```

## 已知限制

- 三角面數偏高（甲片每片都是實體）。大量士兵同時上場時需要另外做低面數的 LOD，把細節交給法線貼圖。
- Unity 沒有內建 glb 匯入，要裝 glTFast 套件，或從 `.blend` 另外匯出 FBX。
- 貼圖是照 T-pose 烘的，縫隙陰影不會隨姿勢改變。
- 臉部貼圖是正面投影，人像原本的光影也在裡面；側臉靠近耳朵的地方是手繪膚色接上去的，被頰甲遮住。
