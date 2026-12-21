using UnityEditor;
using UnityEngine;

namespace Game2048.EditorTools
{
    /// <summary>
    /// 把 Resources/Audio 下的音乐按 Vorbis 压缩导入，并允许后台加载，
    /// 这样手机上循环播放不占太多内存，切场景也不会卡一下。
    /// </summary>
    public sealed class AudioImporterSettings : AssetPostprocessor
    {
        const string AudioFolder = "/Resources/Audio/";

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (path.IndexOf(AudioFolder, System.StringComparison.Ordinal) < 0) return;

            var importer = (AudioImporter)assetImporter;

            // 只改采样设置，其余走 Unity 默认，避免不同版本属性差异
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.72f;
            settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            settings.sampleRateOverride = 44100;
            importer.defaultSampleSettings = settings;
        }
    }
}
