using UnityEditor;
using UnityEngine;

namespace CoverShooter.EditorTools
{
    /// <summary>
    /// 角色和場景圖片的匯入設定。專案不收 .meta，所以用程式指定：不壓縮、不縮放成 2 的次方。
    /// GIF 轉成的格子圖不做縮小用的多層貼圖，免得相鄰的格子互相沾色。
    /// 場景的圖要能讀出像素，遊戲才做得出敵人受擊閃白用的全白版本。
    /// </summary>
    public sealed class CharacterImageImporter : AssetPostprocessor
    {
        private const string Images = "Assets/Resources/Characters/";
        private const string Sheets = "Assets/Resources/Generated/Characters/";
        private const string Themes = "Assets/Resources/Themes/";

        public override uint GetVersion() => 3;

        private void OnPreprocessTexture()
        {
            bool sheet = assetPath.StartsWith(Sheets);
            bool theme = assetPath.StartsWith(Themes);
            if (!sheet && !theme && !assetPath.StartsWith(Images))
                return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = !sheet;
            importer.isReadable = theme;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
        }
    }
}
