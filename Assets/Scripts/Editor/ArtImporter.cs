using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game2048.EditorTools
{
    /// <summary>
    /// 自动把 Resources/Art 下的贴图按 Sprite 导入，并给按钮配好九宫格边距。
    /// 少了这一步，图片会是默认的 Texture 类型，Resources.Load&lt;Sprite&gt; 会拿到 null。
    /// </summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        const string ArtFolder = "/Resources/Art/";

        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');

            // 应用图标单独处理：无压缩 + 1024，避免 Unity 提示“图标被压缩”
            bool isAppIcon = path.EndsWith("/AppIcon.png", System.StringComparison.Ordinal)
                          || path.EndsWith("/icon_bg.png", System.StringComparison.Ordinal)
                          || path.EndsWith("/icon_fg.png", System.StringComparison.Ordinal);

            if (isAppIcon)
            {
                var iconImporter = (TextureImporter)assetImporter;
                iconImporter.textureType = TextureImporterType.Default;
                iconImporter.alphaIsTransparency = true;
                iconImporter.mipmapEnabled = false;
                iconImporter.npotScale = TextureImporterNPOTScale.None;
                iconImporter.maxTextureSize = 1024;
                iconImporter.textureCompression = TextureImporterCompression.Uncompressed;
                iconImporter.filterMode = FilterMode.Bilinear;
                iconImporter.wrapMode = TextureWrapMode.Clamp;
                return;
            }

            if (path.IndexOf(ArtFolder, System.StringComparison.Ordinal) < 0) return;

            var importer = (TextureImporter)assetImporter;
            string fileName = Path.GetFileNameWithoutExtension(path);
            bool isPhoto = fileName.StartsWith("bg_") || fileName.StartsWith("home_bg");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = !isPhoto;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.spritePixelsPerUnit = 100f;

            if (isPhoto)
            {
                // 风景照体积大，压缩存储；尺寸给足，全屏显示不糊
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }
            else
            {
                // UI 贴图用无压缩，避免手机端色带与块状伪影
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = isPhoto ? Vector4.zero : BorderFor(fileName);
            importer.SetTextureSettings(settings);
        }

        static Vector4 BorderFor(string fileName)
        {
            // 只有会被拉伸的面板/按钮需要九宫格保护圆角。
            // 主按钮是固定宽高比（和棋盘同宽），直接整张拉伸即可。
            if (fileName == "button_gold") return Vector4.zero;
            if (fileName == "button_gold_small") return new Vector4(48f, 40f, 48f, 40f);
            if (fileName == "button_dark" || fileName == "button_ghost") return new Vector4(56f, 45f, 56f, 45f);
            if (fileName == "card_modal" || fileName == "card_tall") return new Vector4(110f, 110f, 110f, 110f);
            if (fileName == "card_home" || fileName == "card_home_locked") return new Vector4(110f, 60f, 110f, 60f);
            return Vector4.zero;
        }
    }
}
