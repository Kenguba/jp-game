using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace JpGame.Editor
{
    /// <summary>
    /// Ensures TextMeshPro's Mobile Distance Field shader is kept in
    /// GraphicsSettings.m_AlwaysIncludedShaders during headless CI builds so
    /// runtime TMP_FontAsset.CreateFontAsset never renders magenta on device.
    /// </summary>
    public class TmpShaderPreprocess : IPreprocessBuildWithReport
    {
        private const string TmpShaderName = "TextMeshPro/Mobile/Distance Field";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var shader = Shader.Find(TmpShaderName);
            if (shader == null)
            {
                Debug.LogWarning($"[TmpShaderPreprocess] Shader '{TmpShaderName}' not found.");
                return;
            }

            var graphics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphics == null || graphics.Length == 0) return;

            var so = new SerializedObject(graphics[0]);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;

            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    return;
            }

            var idx = list.arraySize;
            list.InsertArrayElementAtIndex(idx);
            list.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"[TmpShaderPreprocess] Added '{TmpShaderName}' to AlwaysIncludedShaders.");
        }
    }
}
