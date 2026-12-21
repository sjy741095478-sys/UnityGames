using UnityEditor;
using UnityEngine;

namespace Game2048.EditorTools
{
    /// <summary>
    /// Resources/Art 下的美术资源统一按高质量导入：
    /// 不压缩（默认的 ASTC 有损压缩会把深色木纹压成糊的浅棕）、不生成 mipmap、
    /// 双线性过滤、保持 sRGB。AI 生成的精细贴图才不会被压成廉价感。
    /// </summary>
    public sealed class ArtImportSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Art/")) return;

            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
