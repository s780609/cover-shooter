# 掩體射擊

單人掩體射擊遊戲，用 Unity 製作，直接在瀏覽器裡玩：

**<https://s780609.github.io/cover-shooter/>**

（要先完成下面的「第一次設定」，網址才會有內容。）

工地機械失控了。你是工地保全，躲在護欄後面撐過五波，最後打倒失控巨械。

## 操作

滑鼠和觸控相同，手機請橫著玩。

| 動作 | 效果 |
|---|---|
| 按住 | 探頭，朝指標位置連續射擊 |
| 放開 | 縮回掩體並自動換彈，換完才會補滿 |

- 探頭時被打中會扣**生命**，縮著時扣**掩體**。掩體壞了就擋不住，生命歸零就輸了。
- 看到紅色瞄準線變粗、閃爍，或紅色子彈飛過來，就放開。
- 盾兵舉盾時幾乎打不動，等盾牌放下再打。
- Boss 胸口核心打開時是在蓄力大招，集中打核心可以打斷它。
- 同時按兩根手指時，以最後按下的那根為準，它放開就縮回。
- 每波結束可以三選一強化，只在這一局有效。

## 第一次設定

每項只要做一次，都直接在 GitHub 網頁上填，不要把帳號密碼寫進檔案。

1. **取得 Unity 授權檔**：安裝 Unity Hub，登入後到 Preferences > Licenses > Add 選免費的 Personal。Windows 的授權檔在 `C:\ProgramData\Unity\Unity_lic.ulf`。
2. **新增三個 Secrets**：[Settings > Secrets and variables > Actions](https://github.com/s780609/cover-shooter/settings/secrets/actions)

   | 名稱 | 內容 |
   |---|---|
   | `UNITY_LICENSE` | `.ulf` 檔案的全部文字 |
   | `UNITY_EMAIL` | Unity 帳號的信箱 |
   | `UNITY_PASSWORD` | Unity 帳號的密碼 |

3. **開啟 Pages**：[Settings > Pages](https://github.com/s780609/cover-shooter/settings/pages) 的 Source 選 **GitHub Actions**。
4. 到 [Actions > build](https://github.com/s780609/cover-shooter/actions/workflows/build.yml) 按 **Run workflow**。

之後每次推到 `main` 都會自動測試、建置並更新網頁。

## 改數值

所有平衡數值都在 [`Assets/Resources/balance.json`](Assets/Resources/balance.json)，不用裝任何東西就能改：

1. 在 GitHub 打開這個檔案，按右上角的鉛筆。
2. 改數字，按 **Commit changes**，直接 commit 到 `main`。
3. 到 [Actions](https://github.com/s780609/cover-shooter/actions) 等它變成綠色，再重新整理遊戲網頁。

測試會用新數值自動試玩。如果變得太難（會閃躲的玩家也贏不了）或太簡單（完全不閃也能贏），測試會失敗，也就不會更新網頁。

### 欄位說明

距離的單位是畫面座標：畫面寬 16、高 9。敵人的 `depth` 從 1（最遠）走到 0（玩家面前）。

**`weapon` 武器**

| 欄位 | 意思 |
|---|---|
| `damage` | 每發傷害 |
| `fireRate` | 每秒幾發 |
| `magazineSize` | 彈匣容量 |
| `reloadSeconds` | 換彈秒數 |
| `pierce` | 一發可以多貫穿幾個敵人 |

**`defender` 玩家**：`maxHealth` 生命上限、`maxCover` 掩體上限。

**`enemies` 一般敵人**（`Rusher` 衝鋒兵、`Rifleman` 槍兵、`Shield` 盾兵）

| 欄位 | 意思 |
|---|---|
| `kind` | 種類名稱 |
| `health` | 生命 |
| `speed` | 每秒前進多少深度 |
| `stopDepth` | 走到哪個深度停下來攻擊 |
| `hitRadius` | 命中判定半徑，會隨距離縮小 |
| `damage` | 每次攻擊的傷害 |
| `attackInterval` | 攻擊間隔秒數（衝鋒兵、槍兵） |
| `aimSeconds` | 槍兵開火前瞄準幾秒，包含在 `attackInterval` 裡 |
| `guardSeconds` | 盾兵舉盾幾秒 |
| `exposedSeconds` | 盾兵放下盾牌後，隔幾秒開火 |
| `guardDamageMultiplier` | 盾兵舉盾時承受的傷害比例，0.1 就是一成 |
| `shotTravelSeconds` | 子彈飛行秒數，也就是玩家的反應時間；0 是貼身攻擊 |

**`boss`**

| 欄位 | 意思 |
|---|---|
| `health`、`speed`、`stopDepth`、`hitRadius` | 和一般敵人相同 |
| `shotDamage`、`shotInterval`、`shotTravelSeconds` | 普通射擊的傷害、間隔、飛行秒數 |
| `chargeInterval` | 每隔幾秒蓄力一次（從開始蓄力算到下次開始） |
| `chargeSeconds` | 蓄力幾秒後放大招 |
| `weakPointOffsetX`、`weakPointOffsetY` | 核心相對身體中心的位置 |
| `weakPointRadius` | 核心的命中半徑 |
| `weakPointDamageMultiplier` | 打中核心的傷害倍率 |
| `breakDamage` | 蓄力期間對核心造成多少傷害才能打斷 |
| `stunSeconds` | 被打斷後癱瘓幾秒 |
| `ultimateDamage`、`ultimateTravelSeconds` | 大招的傷害、飛行秒數 |

**`upgrades` 強化**

| 欄位 | 意思 |
|---|---|
| `damageMultiplier`、`fireRateMultiplier` | 傷害、射速乘上多少 |
| `magazineBonus` | 彈匣加幾發 |
| `reloadMultiplier`、`minReloadSeconds` | 換彈時間乘上多少、最短幾秒 |
| `pierceBonus`、`maxPierce` | 貫穿加多少、上限 |
| `repairAmount`、`healAmount` | 修復掩體、恢復生命的量 |

**`waves` 波次**

| 欄位 | 意思 |
|---|---|
| `spawnInterval` | 每隔幾秒出現一個敵人 |
| `groups` | 這一波有哪些敵人（`kind`）、各幾個（`count`），會平均交錯出場 |
| `boss` | `true` 表示 Boss 波：Boss 馬上出場，`groups` 的敵人每隔 `spawnInterval` 補一個，直到 Boss 倒下 |

**`spawnHalfWidth`**：敵人出場的左右範圍，5.5 表示 -5.5 到 5.5。

**`effects` 手感**（不影響輸贏）

| 欄位 | 意思 |
|---|---|
| `playerHitShake`、`coverBreakShake`、`bossBreakShake` | 被打中、掩體毀掉、打斷 Boss 時的震動幅度，0 是關閉 |
| `shakeSeconds` | 震動幾秒 |
| `hitStopSeconds` | 打斷 Boss 時停頓幾秒 |
| `slowMotionSeconds`、`slowMotionScale` | 停頓後慢動作幾秒、慢到幾倍速 |

## 專案結構

| 資料夾 | 內容 |
|---|---|
| `Assets/Scripts/Core` | 遊戲規則，不依賴 Unity，可以用 `dotnet test` 測試 |
| `Assets/Scripts/Art` | 用程式畫的造型和合成的音效，不依賴 Unity |
| `Assets/Scripts/Game` | Unity 的畫面、輸入、介面、特效、聲音 |
| `Assets/Editor` | 網頁版的建置程式 |
| `Tests/Core.Tests` | 規則測試與自動試玩 |
| `Tools` | 造型預覽、字型縮減 |

```bash
dotnet test Tests/Core.Tests
```

造型可以輸出成 PNG 預覽：

```bash
dotnet run --project Tools/ArtPreview -- 輸出資料夾
```

### 新增強化

1. 在 [`Upgrades.cs`](Assets/Scripts/Core/Upgrades.cs) 的 `All` 加一筆：名稱、說明、什麼時候會出現、選了之後的效果。
2. 用到的新數值加進 `Balance.cs` 的 `UpgradeBalance` 和 `balance.json`。
3. 在 [`Icons.cs`](Assets/Scripts/Art/Icons.cs) 用同樣的 Id 畫圖示，沒畫會顯示星星。

### 新增敵人

1. 在 [`Enemy.cs`](Assets/Scripts/Core/Enemy.cs) 的 `EnemyKind` 加上名稱，並在 `BeginCycle` 和 `Tick` 寫它的攻擊循環。
2. 在 `balance.json` 的 `enemies` 加一筆，再放進 `waves`。
3. 在 [`Figures.cs`](Assets/Scripts/Art/Figures.cs) 畫造型，並在 [`EnemyView.cs`](Assets/Scripts/Game/EnemyView.cs) 的 `BodySprite`、`Preload` 和 `MuzzlePosition` 加上它。

### 改介面文字

網頁版沒有系統字型，只有內嵌的字能顯示。程式裡的文字用到新的字時要重新產生字型，否則 CI 會列出缺少的字並失敗：

```bash
pip install fonttools
```

```bash
python3 Tools/build_font.py
```

## 建置失敗時

到 [Actions](https://github.com/s780609/cover-shooter/actions) 點開失敗的那一次，看是哪個步驟：

| 失敗的地方 | 先檢查 |
|---|---|
| `test` 的 `dotnet test` | 剛改的數值讓試玩結果超出範圍，或 `balance.json` 少了逗號、欄位拼錯 |
| `test` 的 `Check font covers all UI text` | 用到新的字，重跑 `Tools/build_font.py` |
| `Check Unity secrets` | 三個 Secrets 沒設定，錯誤訊息會列出缺哪個 |
| `unity-builder`，訊息提到 license、activation 或 serial | 授權過期，或 Unity 密碼改過。重新取得 `.ulf` 並更新 Secrets |
| `unity-builder`，訊息是 `error CS…` | 程式編譯錯誤 |
| `unity-builder`，找不到映像檔 | `ProjectVersion.txt` 的版本在 [unityci/editor](https://hub.docker.com/r/unityci/editor/tags) 沒有對應的 webgl 映像檔 |
| `Check Pages source` | Settings > Pages 的 Source 不是 GitHub Actions |

## 素材

造型和音效都由程式產生。字型是 [Noto Sans TC](https://fonts.google.com/noto/specimen/Noto+Sans+TC)，採 SIL Open Font License，授權內容在 [`OFL.txt`](Assets/Resources/Fonts/OFL.txt)。
