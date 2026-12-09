using System;
using UnityEngine;

namespace JpGame.UI
{
    /// <summary>
    /// Minimal in-game WebView entrance (ken's order, 00012R): opens a
    /// full-screen android.webkit.WebView over the Unity view, built purely
    /// on AndroidJavaObject — no native plugin to maintain, no third-party
    /// package, no JS bridge either way. A native close button and the
    /// Android back key (delivered to Unity as KeyCode.Escape, routed by
    /// WebViewHost) both tear it down, and the game resumes untouched
    /// underneath. Editor / non-Android fallback: system browser.
    /// </summary>
    public static class WebViewOpener
    {
        /// <summary>Ken's H5 word site, the WebView entrance target.</summary>
        public const string DictionaryUrl = "https://word.jpedu.asia";

        public static bool IsOpen { get; private set; }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _container;
        private static AndroidJavaObject _webView;
        private static WebViewHost _host;
#endif

        public static void Open(string url)
        {
            if (IsOpen) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            IsOpen = true;
            var hostGo = new GameObject("WebViewHost");
            _host = hostGo.AddComponent<WebViewHost>();
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() => Build(activity, url)));
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Close();
            }
#else
            Application.OpenURL(url);
#endif
        }

        public static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_host != null)
            {
                UnityEngine.Object.Destroy(_host.gameObject);
                _host = null;
            }
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(Teardown));
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // Runs on the Android UI thread.
        private static void Build(AndroidJavaObject activity, string url)
        {
            try
            {
                _container = new AndroidJavaObject("android.widget.FrameLayout", activity);
                var decor = activity.Call<AndroidJavaObject>("getWindow")
                                    .Call<AndroidJavaObject>("getDecorView");
                decor.Call("addView", _container, MatchParent());

                _webView = new AndroidJavaObject("android.webkit.WebView", activity);
                var settings = _webView.Call<AndroidJavaObject>("getSettings");
                settings.Call("setJavaScriptEnabled", true);
                settings.Call("setDomStorageEnabled", true);
                // Plain client: link taps stay inside this WebView instead of
                // being handed to the system browser as ACTION_VIEW intents.
                _webView.Call("setWebViewClient", new AndroidJavaObject("android.webkit.WebViewClient"));
                _container.Call("addView", _webView, MatchParent());
                _webView.Call("loadUrl", url);
                _webView.Call("requestFocus");

                var closeBtn = new AndroidJavaObject("android.widget.Button", activity);
                closeBtn.Call("setText", "关闭 ✕");
                // FrameLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT, Gravity.TOP | Gravity.END)
                var btnLp = new AndroidJavaObject("android.widget.FrameLayout$LayoutParams", -2, -2, 48 | 8388613);
                btnLp.Call("setMargins", 0, 24, 24, 0);
                closeBtn.Call("setOnClickListener", new CloseClickListener());
                _container.Call("addView", closeBtn, btnLp);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Close();
            }
        }

        // Runs on the Android UI thread.
        private static void Teardown()
        {
            if (_webView != null)
            {
                _webView.Call("stopLoading");
                _webView.Call("destroy");
                _webView.Dispose();
                _webView = null;
            }
            if (_container != null)
            {
                var parent = _container.Call<AndroidJavaObject>("getParent");
                if (parent != null) parent.Call("removeView", _container);
                _container.Dispose();
                _container = null;
            }
        }

        private static AndroidJavaObject MatchParent()
        {
            // FrameLayout.LayoutParams(MATCH_PARENT, MATCH_PARENT)
            return new AndroidJavaObject("android.widget.FrameLayout$LayoutParams", -1, -1);
        }

        private sealed class CloseClickListener : AndroidJavaProxy
        {
            public CloseClickListener() : base("android.view.View$OnClickListener") { }

            // Invoked on the Android UI thread.
            public void onClick(AndroidJavaObject view) => Close();
        }
#endif
    }
}
