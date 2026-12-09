using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FDSGAME.Editor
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
        /// finds nothing (observed in the 00004R first build log). A direct
        /// package-path load and a by-filename search also missed in the
        /// second build, so the lookup is now a full scan: enumerate every
        /// Shader asset in the AssetDatabase (project + packages) and
        /// match on the shader's declared name, logging what was seen so
        /// a further miss is diagnosable from the build log alone.
        /// </summary>
        private static Shader FindTmpShader()
        {
            var shader = Shader.Find(TmpShaderName);
            if (shader != null) return shader;

            var guids = AssetDatabase.FindAssets("t:Shader");
            Debug.Log($"[TmpShaderPreprocess] Scanning {guids.Length} shader assets for '{TmpShaderName}'.");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var candidate = AssetDatabase.LoadAssetAtPath<Shader>(path);
                if (candidate == null) continue;
                Debug.Log($"[TmpShaderPreprocess]   shader asset: {path} -> '{candidate.name}'");
                if (candidate.name == TmpShaderName) return candidate;
            }
            return null;
        }
    }
}
