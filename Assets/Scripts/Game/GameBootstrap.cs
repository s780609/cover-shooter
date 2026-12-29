using System;
using System.Collections.Generic;
using CoverShooter.Core;
using UnityEngine;
using UnityEngine.Scripting;

namespace CoverShooter.Game
{
    /// <summary>
    /// 場景裡唯一的物件，其他東西都由它在執行時建立。
    /// 每次更新：讀輸入 → 推進規則 → 更新畫面 → 播放事件的特效與音效。
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private readonly ScreenLayout layout = new ScreenLayout();
        private PointerInput pointer;
        private GameSession session;
        private WorldView world;
        private Hud hud;
        private Effects effects;
        private Sfx sfx;
        private Camera gameCamera;
        // 開場先把可以抽換的圖讀進來，讀完才建立遊戲
        private ArtLoader loader;
        private GameObject loadingScreen;
        private Transform loadingFill;

        private void Awake()
        {
            CreateCameras();
            loader = new ArtLoader(FromUrl(Application.absoluteURL, "character"));

            loadingScreen = new GameObject("Loading");
            SpriteRenderer back = ShapeFactory.NewRenderer("Back", loadingScreen.transform, ShapeFactory.Square, 0);
            back.color = new Color(0.2f, 0.08f, 0.12f);
            back.transform.localScale = new Vector3(LoadingWidth + 0.1f, 0.22f, 1f);
            SpriteRenderer fill = ShapeFactory.NewRenderer("Fill", loadingScreen.transform, ShapeFactory.Square, 1);
            fill.color = new Color(0.95f, 0.76f, 0.31f);
            loadingFill = fill.transform;
            ShowLoading(0f);
        }

        private const float LoadingWidth = 4f;

        private void ShowLoading(float progress)
        {
            float width = Mathf.Max(0.01f, LoadingWidth * progress);
            loadingFill.localScale = new Vector3(width, 0.12f, 1f);
            loadingFill.localPosition = new Vector3((width - LoadingWidth) / 2f, 0f, 0f);
        }

        private void Build()
        {
            loadingScreen.SetActive(false);
            Destroy(loadingScreen);
            loader = null;
            ArtFiles.Finish();

            TextAsset json = Resources.Load<TextAsset>("balance");
            Balance balance = JsonUtility.FromJson<Balance>(json.text);

            pointer = new PointerInput(layout, balance.controls.touchAimSpeed);
            session = new GameSession(balance, Environment.TickCount);

            // 會震動的東西放 World，介面放 Overlay
            Transform worldRoot = new GameObject("World").transform;
            Transform overlay = new GameObject("Overlay").transform;
            world = new WorldView(worldRoot, balance, CharacterSkin.Load(ChosenCharacter()));
            hud = new Hud(overlay);
            effects = new Effects(balance.effects, worldRoot, overlay, world, hud);
            sfx = new Sfx(gameObject);
        }

        /// <summary>character.json 指定的角色；網址加上 ?character=名稱 可以臨時換一個來看。</summary>
        private static string ChosenCharacter()
        {
            string name = FromUrl(Application.absoluteURL, "character");
            if (name.Length == 0)
            {
                string json = ArtFiles.Text("character");
                name = json == null ? "" : JsonUtility.FromJson<CharacterChoice>(json).use ?? "";
            }
            foreach (char c in name)
            {
                if (!char.IsLetterOrDigit(c) && c != '-' && c != '_')
                    return CharacterSkin.Default;
            }
            return name.Length == 0 ? CharacterSkin.Default : name;
        }

        private static string FromUrl(string url, string key)
        {
            int query = (url ?? "").IndexOf('?');
            if (query < 0)
                return "";
            foreach (string pair in url.Substring(query + 1).Split('&', '#'))
            {
                if (pair.StartsWith(key + "="))
                    return pair.Substring(key.Length + 1);
            }
            return "";
        }

        private void Update()
        {
            UpdateLayout();
            if (loader != null)
            {
                loader.Update();
                ShowLoading(loader.Progress);
                if (!loader.IsDone)
                    return;
                Build();
            }
            pointer.Refresh();
            Perform(hud.UpdateButtons(pointer));

            float dt = Time.deltaTime;
            float gameDt = effects.TimeWarp.Apply(dt);
            // 每一波的最後一擊：規則已經停了，畫面跟著放慢把它播完
            bool finishing = effects.TimeWarp.IsFinishing;
            if (finishing)
                dt = gameDt;
            session.Tick(gameDt, new PlayerInput
            {
                Held = pointer.Held && !hud.IsPressingButton,
                AimX = pointer.Aim.x,
                AimY = pointer.Aim.y,
            });

            // 先更新畫面再放特效，剛探頭的第一發才會從轉好方向的槍口射出
            world.Sync(session, pointer.Aim, dt);
            List<GameEvent> events = session.DrainEvents();
            effects.Handle(events);
            sfx.Handle(events);

            effects.Update(session, dt);
            hud.Sync(session, pointer.Aim, dt, effects.TimeWarp.IsFinishing);
            // 戰鬥中用遊戲的準心代替系統游標
            Cursor.visible = session.Phase != SessionPhase.Fighting || !pointer.Inside;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                LosePointer();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                LosePointer();
        }

        /// <summary>網頁模板在指標離開頁面、觸控被取消時呼叫（SendMessage）。</summary>
        // 程式裡沒有人直接呼叫它，標記後建置才不會把它當成沒用到而移除
        [Preserve]
        public void OnPointerLost() => LosePointer();

        private void LosePointer()
        {
            // 分頁切換可能在 Awake 之前就通知
            pointer?.Lose();
            hud?.ResetPresses();
        }

        private void Perform(HudAction action)
        {
            switch (action)
            {
                case HudAction.None:
                    return;
                case HudAction.Start:
                    sfx.Initialize();
                    pointer.CenterAim();
                    session.Start();
                    break;
                case HudAction.Restart:
                    effects.Clear();
                    pointer.CenterAim();
                    session.Restart(Environment.TickCount);
                    break;
                case HudAction.ToggleSound:
                    sfx.Toggle();
                    hud.ShowSound(sfx.IsOn);
                    break;
                case HudAction.PickCard:
                    // 牌還在翻，等演出播完才套用
                    break;
                default:
                    // 演出播完了，點擊的聲音在選的時候已經放過
                    session.ChooseUpgrade(action - HudAction.ChooseFirst);
                    return;
            }
            sfx.PlayClick();
        }

        private void CreateCameras()
        {
            // 底層鏡頭把遊戲畫面以外的部分塗黑
            Camera back = NewCamera("Black Bars", -10f);
            back.cullingMask = 0;
            back.backgroundColor = Color.black;

            gameCamera = NewCamera("Game Camera", 0f);
            gameCamera.backgroundColor = Color.black;
            gameCamera.gameObject.AddComponent<AudioListener>();
        }

        private static Camera NewCamera(string name, float depth)
        {
            var result = new GameObject(name).AddComponent<Camera>();
            result.orthographic = true;
            result.clearFlags = CameraClearFlags.SolidColor;
            result.depth = depth;
            result.transform.position = new Vector3(0f, 0f, -10f);
            return result;
        }

        private void UpdateLayout()
        {
            layout.Resize(Screen.width, Screen.height);
            // 手機直立時整個場地換成 9 × 16：規則、畫面、介面都跟著換
            Projection.Portrait = layout.IsPortrait;
            gameCamera.orthographicSize = layout.GameHeight / 2f;
            gameCamera.rect = new Rect(layout.ViewX, layout.ViewY, layout.ViewWidth, layout.ViewHeight);
            hud?.SetPortrait(layout.IsPortrait);
        }
    }
}
