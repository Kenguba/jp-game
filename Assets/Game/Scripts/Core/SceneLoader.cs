using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FDSGAME.Core
{
    /// <summary>
    /// Async scene loading on Unity's built-in SceneManager (no Addressables
    /// dependency yet — that is the planned next layer, see README). Progress
    /// is reported 0..1 with the usual AsyncOperation 0.9 plateau mapped so
    /// the loading bar reaches 1 only when the scene actually activates.
    /// </summary>
    public static class SceneLoader
    {
        public static IEnumerator LoadSceneAsync(string sceneName, Action<float> onProgress)
        {
            var op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError($"[SceneLoader] scene '{sceneName}' not found — " +
                               "is it in EditorBuildSettings?");
                yield break;
            }
            op.allowSceneActivation = false;

            while (op.progress < 0.9f)
            {
                onProgress?.Invoke(Mathf.Clamp01(op.progress / 0.9f));
                yield return null;
            }
            onProgress?.Invoke(1f);

            // One frame at 100% so the player sees the bar complete.
            yield return null;
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
        }
    }
}
