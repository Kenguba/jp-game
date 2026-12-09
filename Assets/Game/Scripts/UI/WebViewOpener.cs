using System;
using UnityEngine;

namespace FDSGAME.UI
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
    ///
    /// 00013R: the chrome follows ken's vivo floating-window recording —
    /// a white card with large rounded corners and a soft shadow, a slim
    /// light top bar with quiet text buttons — and gestures no longer
    /// reflow the page every frame: the WebView's size is pinned while
    /// a resize runs and only adopts the final size when the finger
    /// lifts, so a resize costs one content layout, on release.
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
                _topBarPx = (int)(40f * density + 0.5f);
                _handlePx = (int)(52f * density + 0.5f);
                _minW = (int)(260f * density + 0.5f);
                _minH = (int)(260f * density + 0.5f);
                var cornerPx = 24f * density;
                var shadowPx = 14f * density;
                var padPx = (int)(12f * density + 0.5f);

                // Initial rect: right ~80% of the screen, full height.
                var winW = (int)(_screenW * 0.8f);
                _curLeft = _screenW - winW;
                _curTop = 0;
                _curW = winW;
                _curH = _screenH;
                _maximized = false;

                _window = new AndroidJavaObject("android.widget.FrameLayout", activity);
                // Floating card, as in ken's recording: white surface,
                // large rounded corners, soft elevation shadow. The
                // GradientDrawable's outline (its rounded shape) is what
                // clipToOutline and the shadow both follow, so the
                // WebView child is clipped to the same rounded corners.
                var cardBg = new AndroidJavaObject("android.graphics.drawable.GradientDrawable");
                cardBg.Call("setColor", -1); // white
                cardBg.Call("setCornerRadius", cornerPx);
                _window.Call("setBackground", cardBg);
                _window.Call("setElevation", shadowPx);
                _window.Call("setClipToOutline", true);

                // ---- top bar: title (drag surface) + maximize + close ----
                var topBar = new AndroidJavaObject("android.widget.LinearLayout", activity);
                topBar.Call("setOrientation", 0); // HORIZONTAL
                // No fill of its own: the white card shows through, so
                // the bar reads as the card's own header (recording).
                topBar.Call("setOnTouchListener", new DragListener());
                _window.Call("addView", topBar,
                    new AndroidJavaObject("android.widget.FrameLayout$LayoutParams", -1, _topBarPx));

                var title = new AndroidJavaObject("android.widget.TextView", activity);
                title.Call("setText", "词典");
                title.Call("setTextColor", Argb(255, 51, 51, 51));
                title.Call("setTextSize", 14f);
                title.Call("setGravity", 16); // CENTER_VERTICAL
                topBar.Call("addView", title,
                    new AndroidJavaObject("android.widget.LinearLayout$LayoutParams", 0, -1, 1f));

                _maxButton = BarButton(activity, "全屏", ToggleMaximize, padPx);
                topBar.Call("addView", _maxButton,
                    new AndroidJavaObject("android.widget.LinearLayout$LayoutParams", -2, -1));

                var closeButton = BarButton(activity, "✕", Close, padPx);
                topBar.Call("addView", closeButton,
                    new AndroidJavaObject("android.widget.LinearLayout$LayoutParams", -2, -1));

                // ---- page ----
                _webView = new AndroidJavaObject("android.webkit.WebView", activity);
                var settings = _webView.Call<AndroidJavaObject>("getSettings");
                settings.Call("setJavaScriptEnabled", true);
                settings.Call("setDomStorageEnabled", true);
                // LOAD_DEFAULT: repeat opens reuse the on-disk HTTP
                // cache instead of cold-loading the page every time.
                settings.Call("setCacheMode", -1);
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
                handle.Call("setTextColor", Argb(150, 90, 90, 90));
                handle.Call("setTextSize", 15f);
                handle.Call("setGravity", 17); // CENTER
                // No box behind the glyph: the recording's window has
                // no visible handle furniture, just the card itself.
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

        // While a resize gesture runs, the WebView keeps the pixel size
        // it had when the finger went down: the window frame follows the
        // finger (the card's white shows in any gap, the page is clipped
        // where the frame is smaller), and the page adopts its final
        // size in a single layout when the finger lifts. Without this,
        // every MOVE event reflows the whole page — the 00012R lag.
        private static void PinWebViewSize()
        {
            if (_webView == null) return;
            var lp = _webView.Call<AndroidJavaObject>("getLayoutParams");
            lp.Set("width", _curW);
            lp.Set("height", Math.Max(1, _curH - _topBarPx));
            _webView.Call("setLayoutParams", lp);
        }

        private static void UnpinWebViewSize()
        {
            if (_webView == null) return;
            var lp = _webView.Call<AndroidJavaObject>("getLayoutParams");
            lp.Set("width", -1);
            lp.Set("height", -1);
            _webView.Call("setLayoutParams", lp);
        }

        // Slim, quiet top-bar action, in the recording's style: dark
        // text on the card's white, no button chrome of its own.
        private static AndroidJavaObject BarButton(AndroidJavaObject activity, string text, Action action, int padPx)
        {
            var b = new AndroidJavaObject("android.widget.TextView", activity);
            b.Call("setText", text);
            b.Call("setTextColor", Argb(255, 51, 51, 51));
            b.Call("setTextSize", 13f);
            b.Call("setGravity", 17); // CENTER
            b.Call("setPadding", padPx, 0, padPx, 0);
            b.Call("setOnClickListener", new ClickListener(action));
            return b;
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
                        PinWebViewSize();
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
                        UnpinWebViewSize();
                        return true;
                    default:
                        return false;
                }
            }
        }
#endif
    }
}
