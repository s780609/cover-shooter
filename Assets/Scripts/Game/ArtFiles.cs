using System;
using System.Collections.Generic;
using System.Text;
using CoverShooter.Core;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine.Networking;
#else
using System.IO;
#endif

namespace CoverShooter.Game
{
    /// <summary>StreamingAssets/art.json：部署時由 Tools/build_art.py 產生的檔案清單。</summary>
    [Serializable]
    public class ArtManifest
    {
        /// <summary>所有檔案內容算出來的代號，接在網址後面，換了圖瀏覽器才不會拿到舊的。</summary>
        public string version;
        /// <summary>character.json 指定的角色；別的角色的圖不用下載。</summary>
        public string character;
        public string[] files;
    }

    /// <summary>
    /// 可以抽換的圖片和設定檔（主題、角色）。它們不打包進遊戲，放在 StreamingAssets，
    /// 開場時才讀進來，所以換圖不用重新建置。路徑不含副檔名，例如 Themes/casino/boss。
    /// </summary>
    public static class ArtFiles
    {
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>();

        /// <summary>沒有這張圖就回傳 null。</summary>
        public static Texture2D Texture(string path) => Textures.TryGetValue(path, out Texture2D texture) ? texture : null;

        /// <summary>JSON 檔的內容；沒有這個檔就回傳 null。</summary>
        public static string Text(string path) => Texts.TryGetValue(path, out string text) ? text : null;

        private static readonly List<KeyValuePair<string, Texture2D>> Pending = new List<KeyValuePair<string, Texture2D>>();

        /// <summary>全部讀完後呼叫一次：照 theme.json 的 brighten 把主題的圖調亮。</summary>
        public static void Finish()
        {
            float brighten = ThemeArt.Settings.brighten;
            byte[] table = Brightness.IsNeeded(brighten) ? Brightness.Table(brighten) : null;
            foreach (KeyValuePair<string, Texture2D> item in Pending)
            {
                Texture2D texture = item.Value;
                if (table != null)
                {
                    Color32[] pixels = texture.GetPixels32();
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = new Color32(table[pixels[i].r], table[pixels[i].g], table[pixels[i].b], pixels[i].a);
                    texture.SetPixels32(pixels);
                }
                texture.Apply(true, !ArtPaths.KeepsPixels(item.Key));
            }
            Pending.Clear();
        }

        public static void Add(string file, byte[] bytes)
        {
            string key = ArtPaths.Key(file);
            if (ArtPaths.IsText(file))
            {
                Texts[key] = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
                return;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, !ArtPaths.IsSheet(file))
            {
                name = key,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            // 主題的圖讀完後可能還要調亮，先留著像素，Finish 再決定要不要放掉
            bool theme = file.StartsWith("Themes/");
            if (texture.LoadImage(bytes, !theme))
            {
                Textures[key] = texture;
                if (theme)
                    Pending.Add(new KeyValuePair<string, Texture2D>(file, texture));
            }
            else
                Debug.LogWarning("Cannot read image " + file);
        }
    }

    /// <summary>開場把 StreamingAssets 裡的圖和設定檔讀進 ArtFiles。每次更新呼叫一次 Update，直到 IsDone。</summary>
    public sealed class ArtLoader
    {
        // 解一張圖要一點時間，一次只解幾張，進度條才會動
        private const int PerFrame = 3;

        private readonly string root = Application.streamingAssetsPath;
        /// <summary>網址用 ?character= 指定的角色，沒指定是空字串。</summary>
        private readonly string asked;
        private int total;

        public bool IsDone { get; private set; }

        public float Progress => total == 0 ? 0f : 1f - Left / (float)total;

#if UNITY_WEBGL && !UNITY_EDITOR
        private const int TimeoutSeconds = 30;

        private readonly List<KeyValuePair<string, UnityWebRequest>> requests = new List<KeyValuePair<string, UnityWebRequest>>();
        private UnityWebRequest manifest;

        public ArtLoader(string askedCharacter)
        {
            asked = askedCharacter ?? "";
            // 清單每次都重新抓，不能用瀏覽器快取的舊清單
            manifest = Send(root + "/" + ArtPaths.Manifest + "?t=" + DateTime.UtcNow.Ticks);
        }

        private int Left => requests.Count;

        public void Update()
        {
            if (IsDone)
                return;
            if (manifest != null)
            {
                if (!manifest.isDone)
                    return;
                ReadManifest();
            }

            int decoded = 0;
            for (int i = 0; i < requests.Count && decoded < PerFrame;)
            {
                UnityWebRequest request = requests[i].Value;
                if (!request.isDone)
                {
                    i++;
                    continue;
                }
                if (request.result == UnityWebRequest.Result.Success)
                    ArtFiles.Add(requests[i].Key, request.downloadHandler.data);
                else
                    // 這行只會出現在瀏覽器的主控台，用英文才不必把字加進遊戲字型
                    Debug.LogWarning("Cannot download " + requests[i].Key + ": " + request.error);
                request.Dispose();
                requests.RemoveAt(i);
                decoded++;
            }
            IsDone = requests.Count == 0;
        }

        private void ReadManifest()
        {
            ArtManifest list = null;
            if (manifest.result == UnityWebRequest.Result.Success)
                list = JsonUtility.FromJson<ArtManifest>(manifest.downloadHandler.text);
            else
                // 沒有清單就全部用程式畫的圖，遊戲照樣能玩
                Debug.LogWarning("Cannot download art.json: " + manifest.error);
            manifest.Dispose();
            manifest = null;

            string character = asked.Length > 0 ? asked : list?.character;
            foreach (string file in list?.files ?? new string[0])
            {
                if (ArtPaths.IsWanted(file) && ArtPaths.IsNeeded(file, character))
                    requests.Add(new KeyValuePair<string, UnityWebRequest>(file, Send(root + "/" + file + "?v=" + list.version)));
            }
            total = requests.Count;
        }

        private static UnityWebRequest Send(string url)
        {
            UnityWebRequest request = UnityWebRequest.Get(url);
            request.timeout = TimeoutSeconds;
            request.SendWebRequest();
            return request;
        }
#else
        // 在編輯器裡直接讀資料夾，不需要清單
        private readonly Queue<string> files = new Queue<string>();

        public ArtLoader(string askedCharacter)
        {
            asked = askedCharacter ?? "";
            if (Directory.Exists(root))
            {
                string character = asked;
                string choice = Path.Combine(root, "character.json");
                if (character.Length == 0 && File.Exists(choice))
                    character = JsonUtility.FromJson<CharacterChoice>(File.ReadAllText(choice)).use;
                foreach (string path in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                {
                    string file = path.Substring(root.Length + 1).Replace('\\', '/');
                    if (ArtPaths.IsWanted(file) && ArtPaths.IsNeeded(file, character))
                        files.Enqueue(file);
                }
            }
            total = files.Count;
        }

        private int Left => files.Count;

        public void Update()
        {
            for (int i = 0; i < PerFrame && files.Count > 0; i++)
            {
                string file = files.Dequeue();
                ArtFiles.Add(file, File.ReadAllBytes(Path.Combine(root, file)));
            }
            IsDone = files.Count == 0;
        }
#endif
    }
}
