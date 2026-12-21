using UnityEditor;
using UnityEngine;

namespace Game2048.EditorTools
{
    /// <summary>
    /// 把 PinballKit 里的 Built-in Standard 材质批量转成 URP/Lit，
    /// 否则切到 URP 管线后会整片粉红。
    /// </summary>
    public static class PinballMaterialUpgrade
    {
        const string Folder = "Assets/PinballKit";

        [MenuItem("2048/转换弹球素材质到 URP", false, 7)]
        public static void Upgrade()
        {
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { Folder });
            int converted = 0;
            int skipped = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;

                string shaderName = mat.shader.name;
                if (shaderName != "Standard" && shaderName != "Legacy Shaders/Diffuse") 
                {
                    skipped++;
                    continue;
                }

                Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Texture normalTex = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
                float gloss = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f;
                Color emission = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;

                var urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit == null) return;

                mat.shader = urpLit;

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (normalTex != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", gloss);

                if (emission.maxColorComponent > 0.01f)
                {
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
                    mat.EnableKeyword("_EMISSION");
                }

                EditorUtility.SetDirty(mat);
                converted++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[2048] 弹球素材质转换完成：转换 " + converted + " 个，跳过 " + skipped + " 个（自定义 shader）。");
        }
    }
}
