using System;

namespace CoverShooter.Core
{
    /// <summary>
    /// 可以抽換的圖片和設定檔在 StreamingAssets 裡的路徑規則。
    /// 這些檔案不打包進遊戲，開場時才讀，所以換圖不用重新建置。
    /// </summary>
    public static class ArtPaths
    {
        /// <summary>部署時產生的檔案清單。</summary>
        public const string Manifest = "art.json";

        public const string DefaultCharacter = "bunny";

        private static readonly string[] CharacterFolders = { "Characters/", "Generated/Characters/" };

        /// <summary>遊戲只讀 PNG 和 JSON；清單本身、跳出資料夾的路徑都不要。</summary>
        public static bool IsWanted(string file)
        {
            if (string.IsNullOrEmpty(file) || file == Manifest || file.Contains("..") || file.StartsWith("/"))
                return false;
            return file.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>別的角色的圖不用讀；預設角色一定讀，因為指定的角色找不到時要用它。</summary>
        public static bool IsNeeded(string file, string character)
        {
            foreach (string prefix in CharacterFolders)
            {
                if (!file.StartsWith(prefix))
                    continue;
                int slash = file.IndexOf('/', prefix.Length);
                if (slash < 0)
                    return true;
                string folder = file.Substring(prefix.Length, slash - prefix.Length);
                return folder == DefaultCharacter || folder == character;
            }
            return true;
        }

        /// <summary>去掉副檔名，就是程式裡用來找這個檔的名稱。</summary>
        public static string Key(string file) => file.Substring(0, file.LastIndexOf('.'));

        public static bool IsText(string file) => file.EndsWith(".json", StringComparison.OrdinalIgnoreCase);

        /// <summary>GIF 轉成的格子圖：不能做縮小用的小圖，不然隔壁那一格的顏色會滲過來。</summary>
        public static bool IsSheet(string file) => file.StartsWith("Generated/");

        /// <summary>敵人受擊要做一張同輪廓的白圖，所以主題的圖要留著像素；背景很大又用不到，就不留。</summary>
        public static bool KeepsPixels(string file) => file.StartsWith("Themes/") && !Key(file).Contains("/background");
    }
}
