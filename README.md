# 失控賭場（掩體射擊）

單人掩體射擊遊戲，用 Unity 製作，直接在瀏覽器裡玩：

**<https://s780609.github.io/cover-shooter/>**

霓虹賭場的機器人失控了。你躲在翻倒的賭桌後面撐過五波，最後打倒失控的吃角子老虎機。

畫面目前還是程式畫的暫時圖；場景、敵人、強化牌的正式圖照 [`docs/assets.md`](docs/assets.md) 放進去就會換掉。

## 操作

滑鼠和觸控相同。手機直立或橫著都能玩：直立時敵人從畫面上方走下來，主角和掩體在底部，生命、彈數等資訊移到最上面。

| 動作 | 效果 |
|---|---|
| 按住 | 探頭，朝準星連續射擊 |
| 放開 | 縮回賭桌後面並自動換彈，換完才會補滿 |

- **滑鼠**：準星跟著游標。
- **觸控**：準星一開始在畫面中間。手指按在畫面任何地方都可以，往哪邊拖準星就往哪邊移，不用按在準星上；放開再按，準星會留在原地。

- 探頭時被打中會扣**生命**，縮著時扣**賭桌**（掩體）。賭桌壞了就擋不住，生命歸零就輸了。
- 冷青色只代表敵人的攻擊：看到青色瞄準線變粗、閃爍，或青色的牌飛過來，就放開。
- 撲克牌衛兵舉牌時幾乎打不動，等牌放下再打。
- 老虎機的轉輪露出來時是在蓄力大招，集中打轉輪可以打斷它，金幣會噴出來；沒打斷就會開出 777。
- 每一波的最後一擊會用慢動作播完。接著發三張牌，翻開後選一張當強化：選中的那張轉一圈亮出來，其他兩張燒掉。
- 同時按兩根手指時，以最後按下的那根為準，它放開就縮回。
- 每波結束可以三選一強化，只在這一局有效。

## 第一次設定

已經設定完成；換 repo 或授權失效時才需要重做。每一項都直接在 GitHub 網頁上填，不要把帳號密碼寫進檔案。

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
| `finisherSeconds`、`finisherScale` | 每一波最後一擊的慢動作播幾秒（真實時間）、慢到幾倍速 |

**`controls` 操作**

| 欄位 | 意思 |
|---|---|
| `touchAimSpeed` | 觸控時手指拖 1 格，準星移動幾格。數字越大越靈敏 |

## 換角色

主角是 `Assets/StreamingAssets/Characters/` 底下的一個資料夾。動作（探頭瞄準、後座力、縮回、換彈）由程式負責，資料夾裡只要放圖，所以換一組圖就能換角色，不用改程式。

1. 在 `Assets/StreamingAssets/Characters/` 底下開一個新資料夾，例如 `mychar`。名稱只能用英數字、`-` 和 `_`。
2. 把圖放進去，檔名照下面的表。最少只要一張 `peek.png` 或 `peek.gif`。
3. 把 [`Assets/StreamingAssets/character.json`](Assets/StreamingAssets/character.json) 的 `use` 改成 `mychar`。

推上去後一兩分鐘就會上線，不用重新建置（見下面的「換圖不用重新建置」）。想先看效果、不換掉現在的角色，可以跳過第 3 步，在網址後面加 `?character=mychar`。

有兩個現成的例子可以照著做：

- [`Characters/bunny`](Assets/StreamingAssets/Characters/bunny)：預設角色，身體、手臂、槍、彈匣分開的 PNG，換彈由程式擺動作。
- [`Characters/bunny-gif`](Assets/StreamingAssets/Characters/bunny-gif)：只有三個 GIF，沒有設定檔。線上可以在網址後面加 `?character=bunny-gif` 看。

### 檔名

整個身體的圖，PNG 或 GIF 都可以（同一個名稱只能留一種）：

| 檔名 | 什麼時候出現 | 沒有這張圖時 |
|---|---|---|
| `peek.png` 或 `peek.gif` | 探頭射擊 | 不能省略 |
| `fire.png` 或 `fire.gif` | 每開一槍的那一瞬間（後座力） | 用 `peek`，由程式做後座力 |
| `duck.png` 或 `duck.gif` | 縮回掩體 | 用 `peek`，整個人往下沉 |
| `reload.gif` 或 `reload.png` | 換彈 | 用 `duck`，由程式擺手臂、槍和彈匣 |

- `peek.gif` 和 `duck.gif` 會照 GIF 原本的速度循環播放。
- `reload.gif` 在每次換彈時從頭播到尾一次，長度自動配合換彈時間（`balance.json` 的 `reloadSeconds`）。播的時候不會另外畫手臂、槍和彈匣，所以槍要畫在 GIF 裡。

分開的零件，只能用 PNG，都可以省略（省略就不畫；火光和彈殼省略時用內建的金色版本）：

| 檔名 | 內容 | 畫的方向 | 對位點 |
|---|---|---|---|
| `gun.png` | 槍，不含彈匣。探頭時會跟著準星轉 | 槍口朝上 | 握把 |
| `magazine.png` | 彈匣 | 插進槍的那一端朝上 | 彈匣中心 |
| `upper_arm.png` | 縮回時靠近鏡頭那隻手的上臂 | 垂直朝下 | 肩膀 |
| `forearm.png` | 同一隻手的前臂和手掌 | 垂直朝下 | 手肘 |
| `muzzle_flash.png` | 槍口火光，每開一槍閃一下 | 火焰朝上噴 | 圖的底邊中央（槍口） |
| `shell.png` | 彈殼，每開一槍從槍身彈出一顆 | 直立 | 圖的中心 |

畫圖時注意：

- 背景要透明。GIF 的透明只有「全透明」和「不透明」兩種，邊緣會比 PNG 粗糙。
- 同一個角色的每張圖用同樣的比例畫（同樣大的人，像素一樣大）。遊戲會把 `peek` 的整張圖當成 3.3 單位高（畫面高 9 單位），其他圖照同樣比例縮放。
- 圖的**底邊中央**會對齊腳底站的位置，所以腳要貼著圖的底邊、人要站在圖的左右中間。
- 圖最長邊不要超過 4096 像素。GIF 格數很多或很大時，建置會自動縮小，最多留 48 格。
- 資料夾裡不能有其他檔名或其他格式的檔案，測試會擋下來，避免檔名打錯卻沒發現。

### 微調：character.json

不放 `character.json` 就全部用預設值。大小或位置不對時，才需要在角色資料夾裡加一個 `character.json`，只寫想改的欄位就好。完整的寫法可以看 [`bunny/character.json`](Assets/StreamingAssets/Characters/bunny/character.json)。

長度單位是遊戲單位：整個畫面寬 16、高 9。位置的原點是身體圖片的對位點（預設是圖的底邊中央），x 往右、y 往上。角度是逆時針的度數。

| 欄位 | 意思 | 預設 |
|---|---|---|
| `scale` | 整個角色放大幾倍 | 1 |
| `peek`、`fire`、`duck`、`reload`、`gun`、`magazine`、`upperArm`、`forearm` | 對應每張圖。`height` 是這張圖在遊戲裡的高度，0 表示自動；`pivotX`、`pivotY` 是對位點在圖上的位置，0 到 1，從左下角算 | 身體是底邊中央 |
| `groundY` | 腳底在身體圖片上的高度，從對位點算；丟掉的舊彈匣也掉到這裡 | 0 |
| `aimGrip` | 探頭時，槍的握把在身體上的位置 | (0.5, 1.75) |
| `restGrip` | 縮回時，槍的握把在身體上的位置 | (0.27, 1.12) |
| `restGunAngle`、`reloadGunAngle` | 縮回時和換彈時槍的角度；0 是槍口朝上，負數往右倒 | -30、-56 |
| `shoulder` | 縮回時，會動的那隻手的肩膀位置 | (0.02, 1.29) |
| `upperArmLength`、`forearmLength` | 肩膀到手肘、手肘到手心的長度 | 0.4、0.42 |
| `pouch` | 新彈匣從身上哪裡拿出來 | (-0.2, 0.79) |
| `muzzle` | 槍口在 `gun.png` 上的位置，從握把算；子彈和槍口火光從這裡出來 | (0, 1.1) |
| `magazineWell` | 彈匣插在 `gun.png` 上的位置，從握把算 | (0.2, 0.12) |
| `supportHand` | 沒在換彈時，手扶在 `gun.png` 上的位置，從握把算 | (0.02, 0.36) |
| `ejectPort` | 彈殼從 `gun.png` 的哪裡彈出來，從握把算 | (0.1, 0.4) |
| `muzzleFlash`、`shell` | 火光和彈殼的圖，寫法和上面每張圖一樣。火光預設高 1.2、對位點在底邊中央；彈殼預設高 0.24 | |
| `aimArm` | 探頭的身體圖**沒有畫**拿槍的手時設成 `true`，遊戲會用 `upper_arm` 和 `forearm` 從肩膀接到槍上，手就會跟著槍動 | false |
| `aimShoulder` | `aimArm` 用的肩膀位置 | (0.3, 2.2) |
| `aimGun` | 探頭的身體圖**已經把槍畫在手上**時設成 `false`，遊戲就不再疊一把槍；瞄左邊時整個人會左右翻面 | true |
| `aimGunAngle` | `aimGun` 是 `false` 時，圖上那把槍的角度 | 0 |
| `waistY`、`bend` | 探頭時從 `waistY`（腰的高度）分成上下半身，上半身跟著瞄準轉，最多轉 `bend` 度，開火時也會被後座力頂一下。`bend` 是 0 就不分 | 0、0 |
| `elbowOut` | 縮回時會動的那隻手，手肘往哪一側彎：`false` 往畫面左邊，`true` 往右邊。手在身體右邊時設成 `true` 才不會折進身體裡 | false |
| `restArm` | 縮回的身體圖**已經畫了**兩隻手時設成 `false`，遊戲就不再疊一隻會動的手，換彈時只有槍和彈匣在動 | true |

沒有 `gun.png` 的角色，子彈還是從 `aimGrip` 加上 `muzzle` 的位置飛出去；槍畫在身體圖裡的話，把 `aimGrip` 調到槍口附近、`muzzle` 設成 0 就會對上。

### 動作寫在哪裡

- [`PlayerView.cs`](Assets/Scripts/Game/PlayerView.cs)：什麼時候用哪張圖、瞄準、受擊閃紅，把下面兩個動作套到圖上。
- [`FireMotion.cs`](Assets/Scripts/Core/FireMotion.cs)：射擊動作。每一發槍往後頂再彈回、上半身被頂得歪一下、整個人被壓一下、槍口閃火光、彈出彈殼；連射時槍口慢慢抬高、左右晃，停火後歸位。
- [`ReloadMotion.cs`](Assets/Scripts/Core/ReloadMotion.cs)：沒有 `reload` 圖時的換彈動作，依序是槍傾斜、抽出舊彈匣丟掉、伸手到 `pouch` 拿新的、彈匣在手上轉一圈、裝上拍緊、槍擺正。
- [`Tools/build_characters.py`](Tools/build_characters.py)：部署時把 GIF 拆成遊戲讀得懂的格子圖。

`bunny` 現在用的是自己準備的圖，原圖放在 [`art-source/bunny`](art-source/bunny)（不會包進遊戲）。程式畫的那一版主角還留在 [`Figures.cs`](Assets/Scripts/Art/Figures.cs) 的 `Player…`，`bunny-gif` 用的就是它；要把它輸出成六張 PNG，指定一個新的資料夾：

```bash
dotnet run --project Tools/ArtPreview -- --character Assets/StreamingAssets/Characters/drawn
```

這個指令會蓋掉資料夾裡同名的圖，不要指到 `bunny`。

## 換場景和敵人的圖

背景、掩體、敵人、Boss、敵人的子彈、強化卡也都可以用 PNG 換掉：照 [`docs/assets.md`](docs/assets.md) 的檔名和大小，把圖放進 [`Assets/StreamingAssets/Themes/casino`](Assets/StreamingAssets/Themes/casino) 就好，不用改程式。沒放的圖會用程式畫的代替，所以可以一張一張補。

`docs/assets.md` 後半有可以直接貼給生成式 AI 的說明和每張圖的提示詞。檔名清單寫在 [`ThemeImages.cs`](Assets/Scripts/Core/ThemeImages.cs)，檔名打錯測試會擋下來。

## 換圖不用重新建置

主角和主題的圖片、`character.json`、`theme.json` 都放在 `Assets/StreamingAssets`。這個資料夾不會打包進遊戲，而是原樣放在網站上，遊戲開場時才下載（開場會先看到一條金色的進度條）。

所以推上 `main` 的內容如果**只動到這個資料夾**（或是說明文件），自動建置會跳過 Unity，直接拿上一次建好的遊戲，換上新的圖片就部署，大約一兩分鐘上線。動到程式、`balance.json`、字型或專案設定時，才會跑完整的建置（約 13 到 15 分鐘）。

- 圖片放在 `Assets/Resources` 不會被讀到，測試會擋下來。
- 部署時 [`Tools/build_art.py`](Tools/build_art.py) 會把 GIF 轉成格子圖，並產生檔案清單 `art.json`。瀏覽器沒辦法列出資料夾，遊戲靠這份清單知道有哪些圖；清單裡的版本代號會接在圖片網址後面，所以換圖後重新整理就會看到新圖。
- 檔名只能用英文、數字、`-` 和 `_`。
- 在自己電腦的 Unity 編輯器裡，遊戲直接讀這個資料夾，不需要清單；要看 GIF 角色的話先跑一次 `python3 Tools/build_characters.py`。

場景和敵人整體太暗或太亮時，改 `Assets/StreamingAssets/Themes/casino/theme.json` 的 `brighten`：1 是原圖，數字越大越亮（現在是 1.5）。這也不用重新建置。

## 專案結構

| 資料夾 | 內容 |
|---|---|
| `Assets/Scripts/Core` | 遊戲規則，不依賴 Unity，可以用 `dotnet test` 測試 |
| `Assets/Scripts/Art` | 用程式畫的造型和合成的音效，不依賴 Unity |
| `Assets/Scripts/Game` | Unity 的畫面、輸入、介面、特效、聲音 |
| `Assets/StreamingAssets/Characters` | 可以抽換的主角：圖片和關節位置（開場才下載，換圖不用重新建置） |
| `Assets/StreamingAssets/Themes` | 可以抽換的場景、敵人、強化卡圖片 |
| `docs/assets.md` | 所有可以換的圖：檔名、大小、對位，和給生成式 AI 的提示詞 |
| `docs/asset-fixes.md` | 目前這批圖的檢查結果，和重做用的提示詞 |
| `Tools/theme_check.py` | 檢查主題圖片的大小和亮度，量背景的牆地交界寫進 `theme.json` |
| `Tools/build_art.py` | 部署時把圖片放到遊戲旁邊，並產生檔案清單 |
| `Assets/Editor` | 網頁版的建置程式 |
| `Tests/Core.Tests` | 規則測試與自動試玩 |
| `Tools` | 造型預覽、字型縮減、GIF 轉格子圖 |
| `art-source` | 角色圖的原始檔，只是備份，不會包進遊戲 |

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

敵人、場景和音效都由程式產生；預設主角 `bunny` 的圖片是自己準備的，`bunny-gif` 的是程式畫的。字型是 [Noto Sans TC](https://fonts.google.com/noto/specimen/Noto+Sans+TC)，採 SIL Open Font License，授權內容在 [`OFL.txt`](Assets/Resources/Fonts/OFL.txt)。
