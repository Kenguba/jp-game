using System;
using UnityEngine;

namespace JpGame.UI
{
    /// <summary>
    /// In-game WebView entrance (ken's order, 00012R), floating-window form
    /// (ken confirmed the behaviour in a screen recording): the page opens
    /// in a window over the game, initially covering the RIGHT ~80% of the
    /// screen. The top bar drags the window anywhere, the bottom-right
    /// corner handle resizes it, the top bar's maximize button toggles
    /// full screen / restore, and its close button (or the Android back
    /// key, routed by WebViewHost) tears it down and returns to the game.
    /// Pure AndroidJavaObject — no native plugin, no third-party package,
    /// no JS bridge either way. Editor / non-Android fallback: browser.
    /// </summary>
    public static class WebViewOpener
    {
        /// <summary>Ken's H5 word site, the WebView entrance target.</summary>
        public const string DictionaryUrl = "https://word.jpedu.asia";

        public static bool IsOpen { get; private set; }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _window;
        private static AndroidJavaObject _webView;
        private static AndroidJavaObject _maxButton;
        private static WebViewHost _host;

        private static int _screenW, _screenH, _topBarPx, _handlePx, _minW, _minH;
        private static int _curLeft, _curTop, _curW, _curH;
        private static int _savedLeft, _savedTop, _savedW, _savedH;
        private static bool _maximized;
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
                var metrics = activity.Call<AndroidJavaObject>("getResources")
                                      .Call<AndroidJavaObject>("getDisplayMetrics");
                _screenW = metrics.Get<int>("widthPixels");
                _screenH = metrics.Get<int>("heightPixels");
                var density = metrics.Get<float>("density");
                _topBarPx = (int)(44f * density + 0.5f);
                _handlePx = (int)(52f * density + 0.5f);
                _minW = (int)(260f * density + 0.5f);
                _minH = (int)(260f * density + 0.5f);

                // Initial rect: right ~80% of the screen, full height.
                var winW = (int)(_screenW * 0.8f);
                _curLeft = _screenW - winW;
                _curTop = 0;
                _curW = winW;
                _curH = _screenH;
                _maximized = false;

                _window = new AndroidJavaObject("android.widget.FrameLayout", activity);
                _window.Call("setBackgroundColor", Argb(255, 13, 16, 22));

                // ---- top bar: title (drag surface) + maximize + close ----
                var topBar = new AndroidJavaObject("android.widget.LinearLayout", activity);
                topBar.Call("setOrientation", 0); // HORIZONTAL
                topBar.Call("setBackgroundColor", Argb(238, 20, 24, 32));
                topBar.Call("setOnTouchListener", new DragListener());
                _window.Call("addView", topBar,
                    new AndroidJavaObject("android.widget.FrameLayout$LayoutParams", -1, _topBarPx));

                var title = new AndroidJavaObject("android.widget.TextView", activity);
                title.Call("setText", "词典");
                title.Call("setTextColor", -1); // white
                title.Call("setTextSize", 15f);
                title.Call("setGravity", 16); // CENTER_VERTICAL
                topBar.Call("addView", title,
                    new AndroidJavaObject("android.widget.LinearLayout$LayoutParams", 0, -1, 1f));

                _maxButton = new AndroidJavaObject("android.widget.Button", activity);
                _maxButton.Call("setText", "全屏");
                _maxButton.Call("setOnClickListener", new ClickListener(ToggleMaximize));
                topBar.Call("addView", _maxButton,
                    new AndroidJavaObject("android.widget.LinearLayout$LayoutParams", -2, -1));

                var closeButton = new AndroidJavaObject("android.widget.Button", activity);
                closeButton.Call("setText", "✕");
                closeButton.Call("setOnClickListener", new ClickListener(Close));
                topBar.Call("addView", closeButton,
                    new AndroidJavaObject("android.widget.LinearLayout$LayoutParams", -2, -1));

                // ---- page ----
                _webView = new AndroidJavaObject("android.webkit.WebView", activity);
                var settings = _webView.Call<AndroidJavaObject>("getSettings");
                settings.Call("setJavaScriptEnabled", true);
                settings.Call("setDomStorageEnabled", true);
                // Plain client: link taps stay inside this WebView instead of
                // being handed to the system browser as ACTION_VIEW intents.
                _webView.Call("setWebViewClient", new AndroidJavaObject("android.webkit.WebViewClient"));
                var webLp = new AndroidJavaObject("android.widget.FrameLayout$LayoutParams", -1, -1);
                webLp.Call("setMargins", 0, _topBarPx, 0, 0);
                _window.Call("addView", _webView, webLp);
                _webView.Call("loadUrl", url);

                // ---- resize handle, bottom-right corner ----
                var handle = new AndroidJavaObject("android.widget.TextView", activity);
                handle.Call("setText", "↘");
                handle.Call("setTextColor", Argb(210, 255, 255, 255));
                handle.Call("setTextSize", 16f);
                handle.Call("setGravity", 17); // CENTER
                handle.Call("setBackgroundColor", Argb(110, 0, 0, 0));
                handle.Call("setOnTouchListener", new ResizeListener());
                _window.Call("addView", handle,
                    // FrameLayout.LayoutParams(size, size, Gravity.BOTTOM | Gravity.END)
                    new AndroidJavaObject("android.widget.FrameLayout$LayoutParams",
                        _handlePx, _handlePx, 80 | 8388613));

                var decor = activity.Call<AndroidJavaObject>("getWindow")
                                    .Call<AndroidJavaObject>("getDecorView");
                var winLp = new AndroidJavaObject("android.widget.FrameLayout$LayoutParams", _curW, _curH);
                winLp.Call("setMargins", _curLeft, _curTop, 0, 0);
                decor.Call("addView", _window, winLp);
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
            if (_window != null)
            {
                var parent = _window.Call<AndroidJavaObject>("getParent");
                if (parent != null) parent.Call("removeView", _window);
                _window.Dispose();
                _window = null;
            }
            _maxButton = null;
            _maximized = false;
        }

        // UI thread only (top-bar button click).
        private static void ToggleMaximize()
        {
            if (_window == null) return;
            if (!_maximized)
            {
                _savedLeft = _curLeft; _savedTop = _curTop;
                _savedW = _curW; _savedH = _curH;
                SetRect(0, 0, _screenW, _screenH);
                _maximized = true;
                _maxButton.Call("setText", "还原");
            }
            else
            {
                SetRect(_savedLeft, _savedTop, _savedW, _savedH);
                _maximized = false;
                _maxButton.Call("setText", "全屏");
            }
        }

        // UI thread only (touch listeners / ToggleMaximize).
        private static void SetRect(int left, int top, int w, int h)
        {
            var lp = _window.Call<AndroidJavaObject>("getLayoutParams");
            lp.Set("width", w);
            lp.Set("height", h);
            lp.Set("leftMargin", left);
            lp.Set("topMargin", top);
            _window.Call("setLayoutParams", lp);
            _curLeft = left; _curTop = top; _curW = w; _curH = h;
        }

        private static int Argb(int a, int r, int g, int b)
        {
            using (var color = new AndroidJavaClass("android.graphics.Color"))
                return color.CallStatic<int>("argb", a, r, g, b);
        }

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);

        private sealed class ClickListener : AndroidJavaProxy
        {
            private readonly Action _action;
            public ClickListener(Action action) : base("android.view.View$OnClickListener") => _action = action;

            // Invoked on the Android UI thread.
            public void onClick(AndroidJavaObject view) => _action();
        }

        /// <summary>Top-bar drag: moves the whole window by raw screen delta.</summary>
        private sealed class DragListener : AndroidJavaProxy
        {
            private float _downRawX, _downRawY;
            private int _downLeft, _downTop;

            public DragListener() : base("android.view.View$OnTouchListener") { }

            public bool onTouch(AndroidJavaObject view, AndroidJavaObject ev)
            {
                if (_maximized) return false;
                var action = ev.Call<int>("getAction") & 255; // ACTION_MASK
                switch (action)
                {
                    case 0: // ACTION_DOWN
                        _downRawX = ev.Call<float>("getRawX");
                        _downRawY = ev.Call<float>("getRawY");
                        _downLeft = _curLeft;
                        _downTop = _curTop;
                        return true;
                    case 2: // ACTION_MOVE
                        var nl = Clamp(_downLeft + (int)(ev.Call<float>("getRawX") - _downRawX),
                                       0, Math.Max(0, _screenW - 120));
                        var nt = Clamp(_downTop + (int)(ev.Call<float>("getRawY") - _downRawY),
                                       0, Math.Max(0, _screenH - _topBarPx));
                        SetRect(nl, nt, _curW, _curH);
                        return true;
                    case 1: // ACTION_UP
                    case 3: // ACTION_CANCEL
                        return true;
                    default:
                        return false;
                }
            }
        }

        /// <summary>Corner-handle drag: resizes the window from its bottom-right.</summary>
        private sealed class ResizeListener : AndroidJavaProxy
        {
            private float _downRawX, _downRawY;
            private int _downW, _downH;

            public ResizeListener() : base("android.view.View$OnTouchListener") { }

            public bool onTouch(AndroidJavaObject view, AndroidJavaObject ev)
            {
                if (_maximized) return false;
                var action = ev.Call<int>("getAction") & 255; // ACTION_MASK
                switch (action)
                {
                    case 0: // ACTION_DOWN
                        _downRawX = ev.Call<float>("getRawX");
                        _downRawY = ev.Call<float>("getRawY");
                        _downW = _curW;
                        _downH = _curH;
                        return true;
                    case 2: // ACTION_MOVE
                        var nw = Clamp(_downW + (int)(ev.Call<float>("getRawX") - _downRawX),
                                       _minW, Math.Max(_minW, _screenW - _curLeft));
                        var nh = Clamp(_downH + (int)(ev.Call<float>("getRawY") - _downRawY),
                                       _minH, Math.Max(_minH, _screenH - _curTop));
                        SetRect(_curLeft, _curTop, nw, nh);
                        return true;
                    case 1: // ACTION_UP
                    case 3: // ACTION_CANCEL
                        return true;
                    default:
                        return false;
                }
            }
        }
#endif
    }
}
