using UnityEditor;
using UnityEngine;

namespace CoverShooter.Editor
{
    /// <summary>
    /// 角色圖片的匯入設定。專案不收 .meta，所以用程式指定：
    /// 不壓縮、不縮放成 2 的次方、程式讀得到像素（受擊閃白要用）。
    /// </summary>
    public sealed class CharacterImageImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/Resources/Characters/";

        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder))
                return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
        }
    }
}
