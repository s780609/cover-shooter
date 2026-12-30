# 戰國初期 魏武卒（重裝步兵）3D 模型

照三視圖設定圖用 Blender 腳本建出來的低多邊形模型，含骨架。只是原始檔備份，不會包進遊戲。

![三視圖](three_view.jpg)
![T-pose 與揮戈測試](rig_test.jpg)

| 檔案 | 內容 |
|---|---|
| `wei_wuzu.blend` | Blender 5.3 檔，開啟後是設定圖的站姿 |
| `wei_wuzu.glb` | glTF 匯出，含骨架和三個動作 |
| `build_wei_wuzu.py` | 產生模型、骨架、動作並輸出上面兩個檔 |
| `render_views.py` | 算三視圖和姿勢預覽圖 |

## 結構

- 座標：Z 向上，角色面向 -Y，單位公尺。Rest pose 是 T-pose。
- 36 個獨立部件各自綁在一根骨頭上（bone parent），共 36 根骨頭、約 2.2 萬個三角面。
- 手臂：`upper_arm`、`pauldron`（披膊）、`forearm`、`hand`、`fingers`、`thumb`，左右各一（`.L` / `.R`）。
- 腿：`thigh`、`tasset`（髀褌，跟著大腿動）、`shin`、`foot`，左右各一。
- 軀幹：`hips`、`spine`、`chest`、`neck`、`head`，另有 `plume`、`flap_front`、`flap_back`、`quiver`、`scabbard`、`bag` 可做次要擺動。
- 武器：戈掛在 `prop.L`，弩掛在 `prop.R`；劍是獨立物件，目前跟著 `scabbard`。
- 動作：`Stand_Ready`（設定圖站姿）、`TPose`、`Strike_Ge`（32 影格單手揮戈，示範用）。

## 重新產生

```bash
blender -b -P build_wei_wuzu.py
```

沒有安裝 Blender 時，也可以用 Python 3.13 加 `pip install bpy==5.3.1` 直接跑這支腳本。尺寸、配色、骨頭位置都在腳本開頭和材質區段。
