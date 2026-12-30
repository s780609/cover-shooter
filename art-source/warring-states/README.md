# 戰國兵種 3D 模型（Blender 腳本）

照設定圖用 Blender 腳本建出來的寫實比例模型，含骨架、蒙皮、動作和烘好的貼圖。每個兵種的身體、臉、武器是分開的組件，組成部隊時可以各自替換；所有人物（步兵、車兵、騎兵）共用同一副 36 根骨頭的骨架，所以臉、劍、動作可以互換。只是原始檔備份，不會包進遊戲。

| 兵種 | 主檔 | 建模腳本 | 設定圖 |
|---|---|---|---|
| 魏武卒（重裝步兵） | `wei_wuzu.glb` | `build_wei_wuzu.py` | — |
| 戟兵（皮甲） | `ji_bing.glb` | `build_ji_bing.py` | `refs/ji_bing.jpg` |
| 戰馬（駕車的服馬） | `horse.glb` | `build_horse.py` | `refs/horse.jpg` |
| 戰車（單輈雙輪） | `chariot.glb` | `build_chariot.py` | `refs/chariot.jpg` |
| 車兵（戰車上的三名乘員） | `che_bing.glb` | `UNIT=che build_ji_bing.py` | `refs/chariot.jpg` |
| 弩兵 | `nu_bing.glb` | `build_bu_zu.py` | `refs/nu_bing.png` |
| 弓兵 | `gong_bing.glb` | `build_bu_zu.py` | `refs/gong_bing.png` |
| 長戟步兵 | `chang_ji.glb` | `build_bu_zu.py` | `refs/chang_ji.png` |
| 盾兵 | `dun_bing.glb` | `build_bu_zu.py` | `refs/dun_bing.png` |
| 秦國銳士 | `qin_ruishi.glb` | `build_bu_zu.py` | `refs/qin_ruishi.png` |
| 重騎兵 | `zhong_qibing.glb` | `build_bu_zu.py` | `refs/zhong_qibing.jpg` |
| 披甲戰馬（重騎兵的坐騎） | `horse_armored.glb` | `UNIT=armored build_horse.py` | `refs/armored_horse.png` |

**魏武卒**

![魏武卒三視圖](previews/wei_wuzu_three_view.jpg)
![三種臉](previews/faces.jpg)
![動作](previews/wei_wuzu_actions.jpg)
![特寫](previews/wei_wuzu_closeup.jpg)

**戟兵**（三視圖、揮戟、蹲下；右邊兩張換了 `Head_B`、`Head_C`）

![戟兵](previews/ji_bing.jpg)

**戰馬**（三視圖、斜側、`Walk`、`Gallop`）

![戰馬](previews/horse.jpg)

**戰車**（車體、兩匹服馬、三名乘員組在一起：車右戟兵、御者、車左弓手）

![戰車](previews/chariot_team.jpg)

**灰綠袍系列**（各為正面、側面、背面，加一個動作；同一副身體換零件）

弩兵（`Aim_Crossbow`）

![弩兵](previews/nu_bing.jpg)

弓兵（`Aim_Bow`）

![弓兵](previews/gong_bing.jpg)

長戟步兵（`Strike_Ji`）

![長戟步兵](previews/chang_ji.jpg)

盾兵（`Strike_Ge`）

![盾兵](previews/dun_bing.jpg)

秦國銳士（`Slash`）

![秦國銳士](previews/qin_ruishi.jpg)

重騎兵（下馬的站姿、`Strike_Spear`）

![重騎兵](previews/zhong_qibing.jpg)

**披甲戰馬**

![披甲戰馬](previews/horse_armored.jpg)

**重騎兵上馬**（上排 `Ride` 配馬的 `Idle`；下排 `Ride_Thrust` 配 `Gallop`）

![重騎兵與披甲戰馬](previews/cavalry.jpg)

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
| `weapons/bow.glb` | 弓（上了弦），座標是 `prop.L` 骨頭的區域座標；弓兵和車左共用 |
| `weapons/crossbow_light.glb` | 弩兵的弩，座標是 `prop.R` |
| `weapons/long_ji.glb`、`ge_long.glb`、`spear.glb`、`long_sword.glb` | 長戟、長柄戈、騎兵的矛、秦銳士的長銅劍，座標都是 `prop.R`；長柄的鐏在站姿時剛好拄地 |
| `weapons/shield.glb` | 盾兵的大盾（紅漆面、銅包邊與盾泡，背面是木板、橫帶和握把），座標是 `prop.L` |
| `wei_wuzu.blend`、`ji_bing.blend` | Blender 5.3 檔，含程序化材質（Cycles）和 UV；三張臉和武器都在裡面，`Head_B`、`Head_C` 預設隱藏 |
| `horse.glb`、`horse.blend` | 戰馬：棗騮馬身、鬃尾、轡頭、鞍墊與挽具；25 根骨頭，動作 `Idle`、`Walk`（32 格循環）、`Gallop`（16 格循環）。`Reins` 是由銜拉到車衡的轡繩，單獨使用時可以關掉 |
| `horse_sdf.py`、`build_horse_organic.py`、`build_horse.py` | 馬身的隱式曲面（照設定圖側面輪廓放樣）→ 取網格存成 `organic/horse.npz` → 骨架、蒙皮、鬃尾、鞍轡、步態、烘貼圖 |
| `preview_horse.py` | 不經 Blender 直接把馬身算成素色圖，並疊上設定圖輪廓比對 |
| `horse_armored.glb`、`horse_armored.blend` | 披甲戰馬：和 `horse.glb` 同一匹馬身、同一張馬身貼圖，換成面簾、頸甲、當胸、搭後、鞍與鞍韉、肚帶、韁繩、束尾；27 根骨頭（多了 `saddle`、`rein`），動作同 `horse.glb`。不含鬃毛（被頸甲蓋住） |
| `horse_barding.py` | 披甲戰馬的馬甲和鞍具，由 `build_horse.py` 在 `UNIT=armored` 時載入 |
| `chariot.glb`、`chariot.blend`、`build_chariot.py` | 戰車車體：車輿、軸、兩輪、輈與衡軛、轡繩；10 根骨頭，動作 `Rest`、`Roll`（輪子轉一圈，48 格循環，車輿微微顛動） |
| `che_bing.glb`、`che_bing.blend` | 車兵主檔：和戟兵同款的皮甲、皮冑，袍是米色；動作多了 `Drive`（御者執轡）、`Hold_Bow`、`Aim_Bow`。**不含武器、髮髻、箭箙** |
| `parts/hair_topknot.glb`、`quiver.glb`、`quiver_strap.glb` | 車左弓手用的零件：束髮髮髻（取代皮冑）、背上的箭箙、箭箙背帶 |
| `nu_bing.glb`、`gong_bing.glb`、`chang_ji.glb`、`dun_bing.glb`、`qin_ruishi.glb`、`zhong_qibing.glb` | 灰綠袍系列六個兵種的主檔，各含身體、甲、該兵種的零件和 `Head_A`。**不含武器** |
| `bu_zu.blend`、`bu_zu_units.json` | 灰綠袍系列的總檔：六個兵種的全部零件和武器都在裡面，預設顯示長戟步兵；`bu_zu_units.json` 列出每個兵種用哪些物件 |
| `assemble_chariot.py`、`assemble_cavalry.py` | 把戰車＋馬＋乘員、騎兵＋披甲戰馬組在一起的示範（也是預覽圖的來源） |
| `soldier_core.py` | 共用核心：骨架、姿勢與動作、幾何工具、甲片、衣領、手、頭、劍、材質、展 UV、烘貼圖、匯出 |
| `build_wei_wuzu.py`、`build_ji_bing.py`、`build_bu_zu.py` | 各兵種自己的造型，建完後呼叫核心烘貼圖並輸出上面的檔。`build_ji_bing.py` 加 `UNIT=che` 就是車兵；`build_bu_zu.py` 一次建出灰綠袍系列六個兵種 |
| `build_organic.py` | 用隱式曲面雕出三種頭型、手臂、握拳的手、靴、護臂、穿草鞋的腳，並把人像對位成臉部貼圖，存成 `organic/*.npz` 和 `organic/face_*.png` |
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

| 弓 | `prop.L` | 弓兵 `Stand_Ready`、`Aim_Bow`，車兵 `Hold_Bow`、`Aim_Bow` |
| 輕弩 | `prop.R` | 弩兵 `Stand_Ready`（右手提弩）、`Aim_Crossbow` |
| 長戟、長柄戈、矛 | `prop.R` | 長戟步兵、盾兵、重騎兵的 `Stand_Ready`（右手拄地）和各自的揮擊動作；矛也配 `Ride`、`Ride_Thrust` |
| 長銅劍 | `prop.R` | 秦銳士 `Stand_Ready`（劍尖朝下）、`Slash` |
| 大盾 | `prop.L` | 盾兵的左手；盾兵的動作都帶著持盾的左臂 |

`prop.L` / `prop.R` 是手掌裡的握點骨頭，換別的武器也是掛在這兩根上。

**灰綠袍系列的零件**：六個兵種是同一副身體（灰綠麻袍、紅繩編綴的暗紅漆皮甲、腰帶、寬褲、劍鞘）加上不同的零件。零件都是主檔裡的獨立物件，要混搭就從 `bu_zu.blend` 或別的主檔拿：

| 零件 | 掛在 | 弩兵 | 弓兵 | 長戟 | 盾兵 | 銳士 | 重騎 |
|---|---|:-:|:-:|:-:|:-:|:-:|:-:|
| `Hair`（頭巾、髮髻、髮簪） | `head` | ● | ● | | | | |
| `Helmet`（冑、護頸甲片、護耳） | `head` | | | ● | ● | ● | ● |
| `Pauldron.L/R`（披膊） | `pauldron` | | | ● | ● | ● | ● |
| `Quiver`（箭箙，掛在右後腰） | `hips` | ● | ● | | | | ● |
| `Quiver_Strap`（斜背帶） | `chest` | ● | ● | | | | |
| `Tasset.L/R`、`Flap_Front/Back`（短甲裙） | `tasset`、`flap_*` | ● | ● | ● | ● | | ● |
| `QinTasset.L/R`、`QinFlap_Front/Back`（及膝長甲裙） | 同上 | | | | | ● | |
| `QinCollar`（盆領）、`QinBrow`（冑的額飾） | `chest`、`head` | | | | | ● | |
| `QinBracer.L/R`（護臂） | 蒙皮 | | | | | ● | ● |
| `QinGreave.L/R`（脛甲） | `shin` | | | | | ● | |
| `Wrap.L/R`（行縢）、`Foot.L/R`（草鞋） | 蒙皮 | ● | ● | ● | ● | ● | |
| `CavBoot.L/R`（長靴） | 蒙皮 | | | | | | ● |
| `CavBowcase`（左腰的弓囊和弓） | `hips` | | | | | | ● |

**戰車**：`chariot.glb` 的骨架上有五根用來對位的骨頭。把人物骨架的原點放到 `seat.L`（車左弓手）、`seat.C`（御者）、`seat.R`（車右戟兵）上，把 `horse.glb` 的原點放到 `hitch.L`、`hitch.R` 上就會對齊：軛剛好架在馬的頸根，轡繩末端剛好在御者 `Drive` 姿勢的兩手。三名乘員都用 `che_bing.glb`：車右戴冑、掛戟（`Stand_Ready`）；御者戴冑、不拿武器（`Drive`）；車左把 `Helmet` 換成 `parts/hair_topknot.glb`，加上 `parts/quiver.glb`、`quiver_strap.glb`，左手掛弓（`Hold_Bow`）。`wheel.L`、`wheel.R` 繞車軸轉，`body` 可以做顛簸。

**騎兵**：`zhong_qibing.glb` 的 `Ride`、`Ride_Thrust` 是騎姿，這兩個動作裡骨架原點就是鞍上的坐點。把騎兵骨架掛到 `horse_armored.glb` 的 `saddle` 骨頭底下（位移和旋轉歸零）就會坐在鞍上並跟著馬身起伏；再把馬的 `rein` 骨頭（韁繩末端，平常搭在鞍前）移到騎兵的 `prop.L`，韁繩就會接到他的左手。右手是矛（`prop.R`）。

## 結構

- 座標：Z 向上，角色面向 -Y，單位公尺。Rest pose 是 T-pose。身高約 1.73 m（不含盔）。匯出的 glb 依 glTF 慣例是 Y 向上（武器例外，見上）。
- 人物 36 根骨頭。三角面數（含一張臉）：魏武卒約 24 萬，戟兵約 26 萬，車兵約 20 萬，灰綠袍系列 21–24 萬；臉每張約 6.1 萬，戈 2,520、弩 2,172、劍 1,480、大盾 14,744、其餘兵器約 1,000–2,600。戰車 3.5 萬。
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
| `Stand_Ready` | 設定圖的站姿：魏武卒持戈提弩，戟兵右手拄戟，其餘兵種各自拿著自己的武器 | 1 |
| `Strike_Ge`（魏武卒、盾兵）/ `Strike_Ji`（戟兵、車兵、長戟步兵）/ `Strike_Spear`（重騎兵）/ `Slash`（秦銳士） | 單手揮擊，示範用 | 1–32 |
| `Aim_Crossbow`（弩兵） | 提弩 → 端平瞄準 | 1–30 |
| `Aim_Bow`（弓兵、車兵） | 持弓 → 開弓瞄準 | 1–30 |
| `Hold_Bow`、`Drive`（車兵） | 車左持弓的站姿；御者雙手執轡 | 1 |
| `Ride`、`Ride_Thrust`（重騎兵） | 騎姿（右手立矛、左手執韁）；騎在馬上往前刺 | 1；1–30 |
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
| `CheBing_CheBody` / `CheArmor` / `CheGear` | 2048 / 4096 / 2048 | 車兵：範圍同戟兵；`CheGear` 另含髮髻、箭箙和背帶 |
| `CheBing_Bow` | 1024 | 弓（弓兵也用這張） |
| `BuZu_BzBody` | 2048 | 灰綠袍系列：手、袖、束腕、褲、行縢、草鞋、腰帶 |
| `BuZu_BzArmor` | 4096 | 胸甲、袍的肩領、短甲裙 |
| `BuZu_BzGear` | 2048 | 頭巾與髮髻、箭箙和背帶、劍鞘 |
| `BuZu_BzHeavy` | 2048 | 冑、披膊 |
| `BuZu_BzQin` | 2048 | 秦銳士的盆領、長甲裙、護臂、脛甲、額飾 |
| `BuZu_BzCav` | 2048 | 重騎兵的長靴、弓囊 |
| `BuZu_BzPole`、`BzShield`、`BzCrossbow` | 2048 / 2048 / 1024 | 長戟、長柄戈、矛、長劍共用一張；大盾；輕弩 |
| `Chariot_ChariotBox` / `ChariotRun` | 4096 / 2048 | 車輿；軸、輪、輈、衡軛、轡繩 |
| `Horse_Horse` / `HorseTack` | 4096 / 2048 | 馬身、鬃、尾；挽具與轡頭 |
| `HorseArmored_Horse` / `HorseArmor` / `HorseSaddle` | 4096 / 4096 / 2048 | 披甲戰馬：馬身（和上面同一張圖）；面簾、頸甲、當胸、搭後；鞍、鞍韉、轡頭、韁繩、束尾 |

`.blend` 保留原本的程序化材質（磨損、銅鏽、麻布織紋、漆面、縫隙陰影，臉則是人像貼圖），要改質感就改那裡再重烘。

## 重新產生

```bash
blender -b -P build_wei_wuzu.py
blender -b -P build_ji_bing.py      # 臉和劍的貼圖直接用 tex_cache/ 裡魏武卒烘好的, 所以要先跑過上面那支
UNIT=che blender -b -P build_ji_bing.py      # 車兵 (連同弓、髮髻、箭箙)
blender -b -P build_bu_zu.py        # 灰綠袍系列六個兵種和它們的武器; 弓的貼圖用車兵烘好的
blender -b -P build_horse.py
UNIT=armored blender -b -P build_horse.py    # 披甲戰馬; 馬身貼圖用上面那支烘好的
blender -b -P build_chariot.py
blender -b -P assemble_chariot.py   # 組合示範 -> chariot_team.blend (不進版控)
blender -b -P assemble_cavalry.py   # 組合示範 -> cavalry_team.blend (不進版控)
```

沒有安裝 Blender 時，也可以用 Python 3.13 加 `pip install bpy==5.3.1` 直接跑這支腳本。烘貼圖用 CPU 大約要二十分鐘；環境變數 `BAKE_SPP` 調取樣數（預設 24），`NOBAKE=1` 只產生 `.blend` 不烘也不匯出。烘好的貼圖會存一份在 `tex_cache/`，只改了臉時可以用 `BAKE_ONLY=Head_A,Head_B,Head_C` 只重烘那幾組。

只有要改臉、手、靴等有機部位的造型時才需要重跑 `build_organic.py`，它另外需要 `scipy` 和 `scikit-image`。三種頭型的差異寫在檔案開頭的 `FACES` 參數表，人像上的特徵點座標寫在 `MARKS`；換一張人像或多加一張臉，就是加一組參數和特徵點：

```bash
python build_organic.py head hair arm hand boot bracer foot
```

## 已知限制

- 三角面數偏高（甲片每片都是實體）。大量士兵同時上場時需要另外做低面數的 LOD，把細節交給法線貼圖。
- Unity 沒有內建 glb 匯入，要裝 glTFast 套件，或從 `.blend` 另外匯出 FBX。
- 貼圖是照 T-pose 烘的，縫隙陰影不會隨姿勢改變。
- 胸甲和腹甲是兩段硬甲，揮擊時腰扭得大，兩段之間會露出一道縫。
- 馬甲的當胸、搭後各自整片跟著一根骨頭，奔跑時不會隨腿擺動；馬耳造型簡單。
- 灰綠袍系列六個主檔各自內嵌同一套貼圖，檔案加起來很大；進引擎後應該共用材質。
- 臉部貼圖是正面投影，人像原本的光影也在裡面；側臉靠近耳朵的地方是手繪膚色接上去的，被頰甲遮住。
