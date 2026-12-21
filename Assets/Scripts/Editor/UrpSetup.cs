using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game2048.EditorTools
{
    /// <summary>
    /// 创建并启用 URP 管线资产。
    /// 纯 UI 部分（2048）不受影响，3D 弹球台才会用到 URP 的光照与后处理。
    /// </summary>
    public static class UrpSetup
    {
        const string Folder = "Assets/Settings";
        const string AssetPath = "Assets/Settings/URP-Asset.asset";
        const string RendererPath = "Assets/Settings/URP-Renderer.asset";

        public static bool IsConfigured
        {
            get { return GraphicsSettings.defaultRenderPipeline != null; }
        }

        [MenuItem("2048/启用 URP 渲染管线", false, 6)]
        public static void Setup()
        {
            if (!Directory.Exists(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }

            var pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
            if (pipelineAsset == null)
            {
                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipelineAsset, AssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;

            EditorUtility.SetDirty(pipelineAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[2048] 已启用 URP 渲染管线：" + AssetPath);
        }
    }
}
