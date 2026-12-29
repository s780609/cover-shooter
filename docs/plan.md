# 掩體射擊遊戲：設計與實作計畫

> **給 Claude Code：** 這份文件包含已同意的設計（第一部分）和實作計畫（第二部分）。請依序執行任務，每個任務完成後 commit。工作環境是雲端，**沒有 Unity 編輯器**，Unity 編譯與輸出都在 GitHub Actions 進行。若有 superpowers，可用 `superpowers:executing-plans` 執行。

**目標：** 用 Unity（C#）做一款單人掩體射擊小品，輸出成 WebAssembly，開網址就能玩。

**架構：** 遊戲規則是不依賴 UnityEngine 的純 C#，用 `dotnet test` 測試。Unity 層只負責輸入、畫面和聲音。GitHub Actions 跑測試、用 GameCI 建置網頁版、部署到 GitHub Pages。

**技術：** Unity 6.7 LTS、C# 9、Input System、uGUI、.NET 8 + NUnit、GitHub Actions、GameCI、GitHub Pages。

---

# 第一部分：設計

## 目的

自己做著玩。好玩、改起來順手最重要，不考慮上架或營利。

## 玩法

- 2D 橫向畫面（16:9）。角色在下方掩體後，敵人從遠處逼近。
- **按住**：探頭，朝指標位置連射。**放開**：縮回掩體並自動換彈。滑鼠和觸控共用。
- 探頭時，敵人的攻擊打到角色；縮回時打到掩體。掩體有耐久，壞了就擋不住。
- 4 波小怪，第 5 波是 Boss。前 4 波每波結束後，從隨機三個強化中選一個。
- 角色血量歸零就失敗，打倒 Boss 就獲勝，兩者都能立刻重來。一局約 5 分鐘。

| 敵人 | 行為 |
|---|---|
| 衝鋒兵 | 直線逼近，到掩體前持續攻擊 |
| 槍兵 | 停在遠處，瞄準後開火 |
| 盾兵 | 舉盾時幾乎不受傷，攻擊前會放下盾牌 |
| Boss | 平時射擊，定期蓄力大招；蓄力時露出弱點，打夠傷害就能打斷 |

強化：傷害、射速、彈匣、換彈速度、穿透彈、修復掩體、回復生命。

## 不做

抽卡、劇情、連線、帳號、存檔、排行榜、後端。

## 失敗的樣子

- 一直按住射擊就能贏，縮回掩體沒有意義。
- 改個數值要動很多程式。

## 考慮過的做法

| 做法 | 取捨 | 結果 |
|---|---|---|
| 單一 HTML + Canvas | 最快能玩，但特效和音效都要自己寫 | 未選 |
| TypeScript + Phaser | 適合擴充，但要熟悉框架 | 未選 |
| .NET WASM（Blazor + Canvas） | 純 .NET、雲端就能完整測試，但缺少遊戲工具 | 未選 |
| **Unity 輸出 WebAssembly** | C#、特效完整；建置慢，雲端要靠 CI | **使用者選擇** |

## 因為全程用雲端而調整的地方

- **數值放在 `balance.json`，不用 ScriptableObject。** 沒有編輯器可以調，JSON 則能直接在 GitHub 網頁上改，推上去就會重新建置。
- **場景由程式建立。** 不手寫場景檔，也不需要拖物件。
- **使用者試玩的方式是開部署後的網址。**

---

# 第二部分：實作計畫

## 使用者要先做的事（一次性）

這三項涉及帳號密碼，**由使用者自己完成，Claude 不要索取或代填**：

1. 在 GitHub 建立 repo。GitHub 免費方案的 Pages 只支援公開 repo；想保持私有，就改部署到其他靜態空間。
2. 取得 Unity Personal 授權檔：在任一台有 Unity Hub 的電腦登入，到 Preferences > Licenses > Add，選免費 Personal 授權。Windows 的檔案在 `C:\ProgramData\Unity\Unity_lic.ulf`。這是唯一會用到本機的步驟，不需要安裝 6.7 編輯器。
3. 在 repo 的 Settings > Secrets and variables > Actions 新增 `UNITY_LICENSE`（`.ulf` 檔全文）、`UNITY_EMAIL`、`UNITY_PASSWORD`；並在 Settings > Pages 把 Source 設為 **GitHub Actions**。

參考：https://game.ci/docs/github/activation

## 全域限制

- Unity 版本以 `ProjectSettings/ProjectVersion.txt` 為準，起始值 `6000.7.1f1`。
- `Assets/Scripts/Core` 不得引用 UnityEngine；asmdef 設 `"noEngineReferences": true`。語法不超過 C# 9。
- asmdef 之間用名稱引用，不用 GUID（repo 裡沒有 `.meta` 檔）。
- 所有平衡數值只存在 `Assets/Resources/balance.json`，程式裡不寫死。
- 不使用 `System.Threading` 或 `Task.Run`，網頁版不可靠。
- 美術與音效用程式產生。唯一的外部素材是 Noto Sans TC 字型（OFL 授權，附上授權檔）。
- 角色與造型都是原創，不模仿現有遊戲角色。
- 介面文字用繁體中文。

## 最可能出問題的情況

每一項都要有測試，負責的任務標在後面。

1. 按住時指標移出視窗，或切換分頁：應視為放開並縮回掩體，不能卡在探頭狀態。（任務 6）
2. 波次結束時手指還按著：不能誤選強化；選完之後也要重新按下才會射擊。（任務 5）
3. 切換分頁回來後 `deltaTime` 很大：不能瞬間被打死，單次更新最多推進 0.1 秒。（任務 5）
4. 強化已達上限，或掩體、生命全滿：不出現沒有效果的選項，且仍有三個可選。（任務 5）
5. 手機直拿：顯示「請把手機橫過來」並暫停。（任務 6）

## 檔案結構

```
.github/workflows/build.yml          測試、建置、部署
Packages/manifest.json
ProjectSettings/ProjectVersion.txt
ProjectSettings/ProjectSettings.asset
Assets/Resources/balance.json        所有數值
Assets/Resources/Fonts/              Noto Sans TC 子集與 OFL.txt
Assets/Editor/WebBuilder.cs          建場景並輸出網頁版
Assets/Scripts/Core/                 規則（CoverShooter.Core）
  Balance.cs  Weapon.cs  Defender.cs  Projection.cs
  Enemy.cs  Boss.cs  Upgrades.cs  GameSession.cs
Assets/Scripts/Game/                 Unity 層（CoverShooter.Game）
  GameBootstrap.cs  PointerInput.cs  ShapeFactory.cs
  WorldView.cs  Hud.cs  Effects.cs  Sfx.cs
Tests/Core.Tests/Core.Tests.csproj   在 Assets 外，Unity 不會載入
README.md
```

---

### 任務 1：先打通「推上 GitHub 就能在瀏覽器看到畫面」

這是風險最高的部分，**先做完並確認網址能開，再寫遊戲**。

**檔案：** `build.yml`、`manifest.json`、`ProjectVersion.txt`、`ProjectSettings.asset`、兩個 asmdef、`WebBuilder.cs`、`GameBootstrap.cs`、`Core.Tests.csproj`、`.gitignore`

**提供：** `CoverShooter.EditorTools.WebBuilder.Build()`；場景裡唯一的物件 `GameBootstrap : MonoBehaviour`，其他物件都由它在執行時建立。

- [ ] **1.** 建立 `Core.Tests.csproj`：目標 `net8.0`、`LangVersion` 9、NUnit，用 `<Compile Include="../../Assets/Scripts/Core/**/*.cs" />` 引入規則程式碼。加一個會通過的測試，執行 `dotnet test Tests/Core.Tests`。若雲端環境連不到 nuget.org，請使用者在環境的網路設定中允許 `api.nuget.org`；在那之前由 CI 執行測試。
- [ ] **2.** `manifest.json` 加入 `com.unity.inputsystem`、`com.unity.ugui`，以及用到的內建模組（audio、particlesystem、physics2d、jsonserialize、ui、imgui）。套件版本要查 Unity 6.7 文件，不要憑印象填。
- [ ] **3.** `ProjectSettings.asset` 只寫必要欄位，包含 `activeInputHandler: 1`（Input System）。其餘讓 Unity 補預設值。
- [ ] **4.** `GameBootstrap` 暫時顯示一個圓，按住時變色，用來確認 Input System 與畫面都正常。
- [ ] **5.** `WebBuilder.Build()` 依序：
  - 建立空場景，加入 `GameBootstrap`，存成 `Assets/Scenes/Main.unity`。
  - 設定 `PlayerSettings.WebGL.compressionFormat = Brotli`、`decompressionFallback = true`（GitHub Pages 不會送 `Content-Encoding`，少了這項會載入失敗）、`PlayerSettings.stripEngineCode = false`、`PlayerSettings.runInBackground = false`。
  - 輸出路徑：有 `-customBuildPath` 參數就用它，沒有就用 `build/WebGL/WebGL`。
  - 建置結果不是 `Succeeded` 就 `EditorApplication.Exit(1)`。
- [ ] **6.** 建立 workflow：

```yaml
name: build
on:
  push:
    branches: [main]
  workflow_dispatch:
permissions:
  contents: read
  pages: write
  id-token: write
concurrency:
  group: pages
  cancel-in-progress: true
jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: 8.0.x }
      - run: dotnet test Tests/Core.Tests
  web:
    needs: test
    runs-on: ubuntu-latest
    environment:
      name: github-pages
      url: ${{ steps.deploy.outputs.page_url }}
    steps:
      - uses: actions/checkout@v4
      - name: Free disk space
        run: sudo rm -rf /usr/local/lib/android /opt/ghc /usr/share/dotnet
      - id: unity
        run: echo "version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)" >> "$GITHUB_OUTPUT"
      - uses: actions/cache@v4
        with:
          path: Library
          key: Library-WebGL-${{ steps.unity.outputs.version }}-${{ github.sha }}
          restore-keys: Library-WebGL-${{ steps.unity.outputs.version }}-
      - uses: game-ci/unity-builder@v5
        env:
          UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
          UNITY_EMAIL: ${{ secrets.UNITY_EMAIL }}
          UNITY_PASSWORD: ${{ secrets.UNITY_PASSWORD }}
        with:
          targetPlatform: WebGL
          buildMethod: CoverShooter.EditorTools.WebBuilder.Build
          customImage: unityci/editor:ubuntu-${{ steps.unity.outputs.version }}-webgl-4
          versioning: None
          allowDirtyBuild: true
      - id: out
        run: |
          index=$(find build -name index.html | head -1)
          test -n "$index"
          sudo chmod -R a+rX build
          echo "dir=$(dirname "$index")" >> "$GITHUB_OUTPUT"
      - uses: actions/upload-pages-artifact@v3
        with: { path: "${{ steps.out.outputs.dir }}" }
      - id: deploy
        uses: actions/deploy-pages@v4
```

- [ ] **7.** 推上 GitHub，等 Actions 變綠，請使用者開網址，確認圓形會隨按住變色。

**已知風險，動手前先查證：**
- 各 action 的主版本以官方 repo 最新說明為準。GameCI 文件同時出現 `unity-builder` v4、v5、v6 的內容。
- `customImage` 結尾的 `-4` 來自[一個公開專案的回報](https://github.com/usersina/gwent-legacy/pull/40)：Unity 6.7 只有第 4 代映像檔，但 v5 預設抓第 3 代，所以會失敗。該頁沒有寫修正後是否成功，請先到 Docker Hub 的 `unityci/editor` 確認標籤存在。
- 如果 6.7 的映像檔或授權一直無法運作，改用 Unity 6.3 LTS，只需改 `ProjectVersion.txt`、套件版本和映像檔標籤。

---

### 任務 2：武器與掩體

**檔案：** `Balance.cs`、`balance.json`、`Weapon.cs`、`Defender.cs`；測試 `WeaponTests.cs`、`DefenderTests.cs`

**提供：**

```csharp
// Balance.cs：全部是 [Serializable] class + public 欄位。
// Unity 用 JsonUtility 讀，測試用 System.Text.Json（IncludeFields = true）。
class Balance { WeaponBalance weapon; DefenderBalance defender; EnemyBalance[] enemies;
                BossBalance boss; UpgradeBalance upgrades; WaveBalance[] waves; }

class Weapon {
  Weapon(WeaponBalance b);
  float Damage; float FireRate; int MagazineSize; float ReloadSeconds; int Pierce; // 強化會修改
  int Ammo { get; }  bool IsReloading { get; }  float ReloadProgress { get; }       // 0..1
  int Tick(float dt, bool peeking);   // 回傳這次發射幾發
}
class Defender {
  Defender(DefenderBalance b);
  float Health, MaxHealth, Cover, MaxCover { get; }  bool IsDead { get; }
  void TakeHit(float damage, bool peeking);
  void RepairCover(float amount);  void Heal(float amount);
}
```

**起始數值：** 傷害 10、射速 8 發/秒、彈匣 24、換彈 1.2 秒、穿透 0；生命 100、掩體 200。

- [ ] **1.** 寫測試：
  - `Peeking_FiresAtFireRate`：探頭 1 秒發射 8 發，剩 16 發。
  - `EmptyMagazine_WhilePeeking_NeverReloads`：打空後再探頭 5 秒，仍是 0 發。
  - `Ducking_ReloadsToFull`：縮回 1.2 秒後回到 24 發。
  - `PeekingMidReload_CancelsReload`：換彈 0.6 秒就探頭，彈數不變，下次從 0 開始換。
  - `FullMagazine_DoesNotReload`。
  - `HitWhilePeeking_DamagesHealthOnly`、`HitWhileDucked_DamagesCoverOnly`。
  - `CoverOverflow_GoesToHealth`：掩體剩 10、受到 30，掩體變 0、生命減 20。
  - `RepairAndHeal_ClampToMax`。
- [ ] **2.** 執行確認失敗，實作，再執行確認通過，commit。

---

### 任務 3：敵人與命中判定

**檔案：** `Projection.cs`、`Enemy.cs`、`balance.json`；測試 `ProjectionTests.cs`、`EnemyTests.cs`

**座標：** 畫面 16 × 9 單位，中心 (0,0)。敵人有 `X`（-6..6）和 `Depth`（1 最遠，0 在掩體前）。

**提供：**

```csharp
static class Projection {           // 假透視
  static ScreenPoint ToScreen(float x, float depth);  // 回傳 X, Y, Scale
}   // depth 1 → Y 2.5、Scale 0.4、X×0.6；depth 0 → Y -2、Scale 1、X×1；中間線性內插

enum EnemyKind { Rusher, Rifleman, Shield, Boss }
enum EnemyState { Advancing, Aiming, Guarding, Exposed, Attacking, Charging, Dead }

class Enemy {
  Enemy(int id, EnemyBalance b, float x);
  int Id; EnemyKind Kind; EnemyState State; float X, Depth, Health, MaxHealth, HitRadius;
  virtual void Tick(float dt, List<Shot> shots);        // 要攻擊時加入 Shot
  virtual float TakeDamage(float damage, float aimX, float aimY); // 回傳實際傷害
}
class Shot { int EnemyId; float Damage; float TimeToImpact; float TravelSeconds; }

static class HitScan {   // 依 Depth 由近到遠，最多命中 1 + pierce 個
  static List<Enemy> Resolve(IReadOnlyList<Enemy> enemies, float aimX, float aimY, int pierce);
}
```

**起始數值**（速度單位為 depth/秒）：

| 種類 | 生命 | 速度 | 停在 | 攻擊 |
|---|---|---|---|---|
| 衝鋒兵 | 30 | 0.12 | 0 | 每 1 秒 8，`TravelSeconds` 0 |
| 槍兵 | 40 | 0.15 | 0.6 | 每 2.5 秒一次，先瞄準 1.2 秒，傷害 8，飛行 0.5 秒 |
| 盾兵 | 80 | 0.08 | 0.45 | 舉盾 3 秒 → 露出 1.2 秒 → 射擊 12；舉盾時只受 10% 傷害 |

`HitRadius` 基準 0.7，實際判定要乘上 `Scale`。

- [ ] **1.** 寫測試：
  - `Projection_Endpoints_MatchSpec`、`Projection_Midpoint_IsLinear`。
  - `Rusher_ReachesCover_ThenAttacksEverySecond`。
  - `Rifleman_StopsAtDepth_AimsBeforeShooting`：開火前一定先進入 `Aiming` 1.2 秒。
  - `Shield_Guarding_TakesTenPercent`、`Shield_Exposed_TakesFullDamage`。
  - `HitScan_HitsNearestFirst`、`HitScan_Pierce1_HitsTwo`、`HitScan_Miss_ReturnsEmpty`、`HitScan_IgnoresDead`。
- [ ] **2.** 失敗 → 實作 → 通過 → commit。

---

### 任務 4：Boss

**檔案：** `Boss.cs`、`balance.json`；測試 `BossTests.cs`

**提供：**

```csharp
class Boss : Enemy {
  float ChargeProgress { get; }   // 0..1
  float BreakRemaining { get; }   // 還差多少傷害能打斷
  ScreenPoint WeakPoint { get; }  // 只有 Charging 時有效
  bool WasInterrupted { get; }    // 本次更新剛被打斷
}
```

**起始數值：** 生命 1500、停在 0.5、判定半徑 2。每 1.5 秒射擊 10；每 12 秒蓄力一次，持續 4 秒。弱點半徑 0.6，命中時傷害 ×2 並累積打斷值，滿 150 就打斷，之後 2 秒不攻擊。沒打斷就造成 150 傷害，走一般的掩體／生命規則。

- [ ] **1.** 寫測試：`ChargesEvery12Seconds`、`WeakPointHit_DealsDouble`、`BodyHit_DoesNotCountTowardBreak`、`Break150_CancelsUltimate`、`Interrupted_IsIdleFor2Seconds`、`UnbrokenCharge_Emits150Shot`、`DoesNotShootWhileCharging`。
- [ ] **2.** 失敗 → 實作 → 通過 → commit。

---

### 任務 5：波次、強化與整局流程

**檔案：** `Upgrades.cs`、`GameSession.cs`、`balance.json`；測試 `UpgradeTests.cs`、`GameSessionTests.cs`、`PlaythroughTests.cs`

**提供：**

```csharp
enum SessionPhase { Ready, Fighting, ChoosingUpgrade, Won, Lost }
struct PlayerInput { bool Held; float AimX; float AimY; }

class GameSession {
  GameSession(Balance balance, int seed);
  SessionPhase Phase; int WaveNumber;               // 1..5
  Weapon Weapon; Defender Defender; bool IsPeeking;
  IReadOnlyList<Enemy> Enemies; IReadOnlyList<Shot> IncomingShots;
  IReadOnlyList<UpgradeOption> Offers;              // 選強化時固定 3 個
  void Start();  void Restart(int seed);
  void Tick(float dt, PlayerInput input);
  void ChooseUpgrade(int index);
  List<GameEvent> DrainEvents();
}
enum GameEventType { ShotFired, EnemyHit, EnemyBlocked, EnemyDied, PlayerHit, CoverHit,
                     CoverBroken, ReloadStarted, ReloadFinished, WaveStarted, WaveCleared,
                     BossCharging, BossInterrupted, Won, Lost }
struct GameEvent { GameEventType Type; int EnemyId; float X, Y, Amount; }
class UpgradeOption { string Id; string Title; string Description; }
```

**強化：** `damage` +25%、`fireRate` +20%、`magazine` +8、`reload` 時間 -20%（下限 0.4 秒）、`pierce` +1（上限 2）、`repair` 掩體 +100、`heal` 生命 +40。

**波次起始值**（依序出場，括號為間隔秒數）：
1. 衝鋒兵 ×12（2.5）
2. 衝鋒兵 ×8、槍兵 ×8 交錯（2.5）
3. 槍兵 ×8、盾兵 ×5、衝鋒兵 ×6 交錯（2.5）
4. 三種各 ×8 交錯（2）
5. Boss，期間每 10 秒出現 1 個衝鋒兵

全部出場且全滅才算清完；第 5 波打倒 Boss 就直接獲勝。

**更新規則：** `dt` 上限 0.1 秒，內部切成最多 1/60 秒一步。進入 `Fighting` 時若指標還按著，要先放開一次才能探頭。

- [ ] **1.** 寫流程與強化測試：
  - `ClearingWave_OffersThreeDistinctUpgrades`、`ChooseUpgrade_StartsNextWave`、`Wave5_BossDeath_Wins`、`ZeroHealth_Loses`、`Restart_ResetsUpgradesAndHealth`。
  - `HeldThroughWaveEnd_DoesNotPeekUntilReleased`。
  - `HugeDelta_AdvancesAtMostPointOneSecond`：`Tick(30f, …)` 最多推進 0.1 秒。
  - `MaxedUpgrades_AreNotOffered`、`FullCoverAndHealth_RepairAndHealNotOffered`。
  - `ChooseUpgrade_InvalidIndexOrPhase_IsIgnored`。
  - `SameSeed_ProducesSameRun`。
- [ ] **2.** 寫自動試玩測試，跑 20 個種子。這是驗證「好不好玩」底線的關鍵：
  - `AlwaysHolding_NeverWins`：永遠按住並瞄準最近的敵人，20 局全輸。
  - `PeekAndDuck_UsuallyWins`：打空彈匣或攻擊 0.25 秒內命中時縮回，換完彈再探頭，Boss 蓄力時優先打弱點；20 局至少贏 14 局。
  - `WinningRun_LastsThreeToSevenMinutes`：上述勝場的模擬時間中位數在 180 到 420 秒。
- [ ] **3.** 失敗 → 實作 → 通過。試玩測試不過時**只調 `balance.json`**，不要放寬測試。上面的起始數值沒有實測過，預期需要調整。commit。

---

### 任務 6：畫面、操作與介面

**檔案：** `GameBootstrap.cs`、`PointerInput.cs`、`ShapeFactory.cs`、`WorldView.cs`、`Hud.cs`、字型

**使用：** 任務 5 的 `GameSession`。Unity 層只讀狀態和事件，不自己算傷害。

- [ ] **1. 字型。** 網頁版沒有系統字型，**不內嵌的話中文會全部消失**。用 `pyftsubset` 把 Noto Sans TC 縮成介面用到的字加上 ASCII，放進 `Resources/Fonts`。寫一個腳本自動收集字元，之後改文字可以重跑。
- [ ] **2. `PointerInput`。** 用 `Pointer.current` 讀取按住狀態與位置，換算成 16 × 9 座標。`OnApplicationFocus(false)`、`OnApplicationPause(true)` 或指標超出畫面時回傳 `Held = false`，並要求重新按下。
- [ ] **3. `ShapeFactory`。** 執行時產生圓、方、三角、盾形的 `Sprite`，用快取避免重複建立。
- [ ] **4. `WorldView`。** 依 `Projection` 擺放敵人，越近排序越前面。要一眼看得出來的狀態：槍兵瞄準時有紅線、盾兵舉盾或露出、Boss 弱點與蓄力圈、飛行中的子彈。角色有探頭與縮回兩個姿勢，掩體依耐久分三階段破損。
- [ ] **5. `Hud`。** 生命、掩體、彈數與換彈進度、波次、準心、Boss 血條；開始、三選一、勝利、失敗畫面。強化卡必須「在卡片上按下並放開」才算選擇。
- [ ] **6. 版面。** 固定 16:9，多餘部分留黑。高大於寬時顯示「請把手機橫過來」並停止更新。網頁模板關閉捲動、長按選取和右鍵選單（`touch-action: none`）。
- [ ] **7.** 推上 GitHub。用無頭瀏覽器開部署網址，檢查 console 沒有錯誤並截圖確認中文有顯示，再請使用者用電腦和手機各玩一局。

---

### 任務 7：手感

**檔案：** `Effects.cs`、`Sfx.cs`、`balance.json`

全部由 `GameEvent` 觸發，不影響規則。

- [ ] **1.** 射擊：槍口閃光、彈道線、準心後座擴散。
- [ ] **2.** 命中：敵人閃白、傷害數字、碎片；打在盾上要用不同的顏色和聲音。
- [ ] **3.** 受擊：畫面邊緣泛紅、鏡頭震動；掩體破壞時震動更強。震動幅度放在 `balance.json`，設 0 就能關閉。
- [ ] **4.** 打斷 Boss：短暫停頓 0.08 秒、慢動作 0.4 秒、大型特效。只縮放傳給 `GameSession.Tick` 的時間，不改 `Time.timeScale`。
- [ ] **5.** 音效用 `AudioClip.Create` + `SetData` 預先合成，不用串流回呼。瀏覽器要使用者互動後才能出聲，所以在按下「開始」時初始化。提供靜音按鈕。
- [ ] **6.** 特效物件用物件池，每種上限 64 個。
- [ ] **7.** 部署後請使用者試玩，依回饋調 `balance.json`。

---

### 任務 8：README

- [ ] 寫明：遊戲網址、操作方式、`balance.json` 每個欄位的意思、在 GitHub 網頁改數值的步驟、怎麼新增一種敵人或強化、授權到期或建置失敗時先檢查什麼。

## 完成的標準

- `dotnet test Tests/Core.Tests` 全數通過，包含自動試玩測試。
- GitHub Actions 成功部署，網址在電腦和手機瀏覽器都能玩完一局。
- 在 GitHub 網頁改 `balance.json` 並 commit，重新部署後數值有變化。
