# 戰國初期 魏武卒（重裝步兵）3D 模型

照三視圖設定圖用 Blender 腳本建出來的寫實比例模型，含骨架與蒙皮。只是原始檔備份，不會包進遊戲。

![三視圖](three_view.jpg)
![T-pose 與揮戈測試](rig_test.jpg)
![臉部與上半身特寫](closeup.jpg)

| 檔案 | 內容 |
|---|---|
| `wei_wuzu.blend` | Blender 5.3 檔，含程序化材質（Cycles），開啟後是設定圖的站姿 |
| `wei_wuzu.glb` | glTF 匯出，含骨架、蒙皮和三個動作；材質是純色加皮膚頂點色 |
| `build_wei_wuzu.py` | 產生模型、骨架、蒙皮、動作、材質並輸出上面兩個檔 |
| `dims.py` | 共用的人體尺寸（肩、肘、腕、髖、膝、踝、頭、握點） |
| `build_organic.py` | 用隱式曲面雕出頭、鬚眉、手臂、握拳的手、靴、護臂，存成 `organic/*.npz` |
| `sdf_tools.py` | 隱式曲面工具（基本形狀、平滑聯集、雜訊、marching cubes） |
| `preview_organic.py` | 單獨預覽 `organic/*.npz` |
| `render_views.py` | 算三視圖和姿勢預覽圖 |

## 結構

- 座標：Z 向上，角色面向 -Y，單位公尺。Rest pose 是 T-pose。身高約 1.73 m（不含盔）。
- 37 個獨立物件、36 根骨頭、約 22.8 萬個三角面。
- 硬質部位（甲、盔、武器、箭箙、劍鞘）各自以 bone parent 綁在一根骨頭上。
- 皮膚、衣袖、褲、靴共 17 個物件用 Armature 蒙皮；物件仍然依肢段分開，但關節兩側共用同一圈頂點的權重，彎曲時不會裂開。
- 手臂：`UpperArm`、`Pauldron`（披膊）、`Forearm`（含護臂）、`Hand`、`Fingers`、`Thumb`，左右各一（`.L` / `.R`），對應骨頭 `upper_arm`、`pauldron`、`forearm`、`hand`、`fingers`、`thumb`。
- 腿：`Thigh`、`Tasset`（髀褌，跟著大腿動）、`Shin`、`Foot`，左右各一。
- 軀幹：`hips`、`spine`、`chest`、`neck`、`head`，另有 `plume`、`flap_front`、`flap_back`、`quiver`、`scabbard`、`bag` 可做次要擺動。
- 武器：戈掛在 `prop.L`，弩掛在 `prop.R`；劍是獨立物件，目前跟著 `scabbard`。
- 動作：`Stand_Ready`（設定圖站姿）、`TPose`、`Strike_Ge`（32 影格單手揮戈，示範用）。

## 重新產生

```bash
blender -b -P build_wei_wuzu.py
```

沒有安裝 Blender 時，也可以用 Python 3.13 加 `pip install bpy==5.3.1` 直接跑這支腳本。

只有要改臉、手、靴等有機部位的造型時才需要重跑 `build_organic.py`，它另外需要 `scipy` 和 `scikit-image`：

```bash
python build_organic.py head hair arm hand boot bracer
```

## 已知限制

- 甲片的磨損、銅鏽、布紋等質感是 Blender 的程序化節點，只存在 `.blend` 裡；`.glb` 只有純色材質，進遊戲引擎前需要烘成貼圖。
- 模型沒有展 UV。
- 三角面數偏高（甲片每片都是實體），要當遊戲內角色用還需要減面或烘法線。
