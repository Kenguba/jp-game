using UnityEngine;

namespace FDSGAME.UI
{
    /// <summary>
    /// Runtime host created by WebViewOpener while the WebView is open and
    /// destroyed on close: routes the Android back key (delivered to Unity
    /// as KeyCode.Escape) to closing the WebView, so back can never fall
    /// through to the game's own back handling while the page is up.
    /// </summary>
    internal sealed class WebViewHost : MonoBehaviour
    {
        private void Update()
        {
            if (WebViewOpener.IsOpen && Input.GetKeyDown(KeyCode.Escape))
                WebViewOpener.Close();
        }
    }
}
