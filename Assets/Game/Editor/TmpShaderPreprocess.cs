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
            var shader = FindTmpShader();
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

        /// <summary>
        /// Shader.Find alone misses in headless CI: the package shader is
        /// not loaded until something references it, so a batch-mode build
        /// finds nothing (observed in the 00004R first build log). Load the
        /// shader asset from the TMP package directly instead, with an
        /// AssetDatabase search as the final fallback.
        /// </summary>
        private static Shader FindTmpShader()
        {
            var shader = Shader.Find(TmpShaderName);
            if (shader != null) return shader;

            shader = AssetDatabase.LoadAssetAtPath<Shader>(
                "Packages/com.unity.textmeshpro/Runtime/Resources/Shaders/TMP_SDF-Mobile.shader");
            if (shader != null) return shader;

            var guids = AssetDatabase.FindAssets("TMP_SDF-Mobile t:Shader");
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<Shader>(
                    AssetDatabase.GUIDToAssetPath(guids[0]));
            return null;
        }
    }
}
