using UnityEngine;
using UnityEngine.UI;

namespace JpGame.UI
{
    /// <summary>
    /// Loading screen shown by the Boot scene while catalogs preload, the
    /// projectile pool warms up, and the world scene loads async. Builds its
    /// own minimal Canvas in code (same convention as the rest of the
    /// scaffold: no hand-authored UI assets needed); a designed prefab can
    /// replace the visuals later behind the same Show/SetProgress/Hide API.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        private Canvas _canvas;
        private Image _barFill;
        private Text _percentText;
        private Text _stepText;

        private void EnsureBuilt()
        {
            if (_canvas != null) return;

            var canvasGo = new GameObject("LoadingCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            var bg = MakeImage(canvasGo.transform, "Background",
                new Color(0.08f, 0.09f, 0.12f, 1f));
            Stretch(bg.rectTransform);

            var title = MakeText(canvasGo.transform, "Title", "jp-game", 64);
            title.rectTransform.anchoredPosition = new Vector2(0f, 90f);

            var barBg = MakeImage(canvasGo.transform, "BarBackground",
                new Color(1f, 1f, 1f, 0.18f));
            barBg.rectTransform.sizeDelta = new Vector2(640f, 26f);
            barBg.rectTransform.anchoredPosition = new Vector2(0f, -10f);

            _barFill = MakeImage(canvasGo.transform, "BarFill",
                new Color(0.35f, 0.85f, 0.45f, 1f));
            _barFill.type = Image.Type.Filled;
            _barFill.fillMethod = Image.FillMethod.Horizontal;
            _barFill.rectTransform.sizeDelta = new Vector2(640f, 26f);
            _barFill.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            _barFill.fillAmount = 0f;

            _stepText = MakeText(canvasGo.transform, "Step", "加载中…", 30);
            _stepText.rectTransform.anchoredPosition = new Vector2(0f, -70f);

            _percentText = MakeText(canvasGo.transform, "Percent", "0%", 30);
            _percentText.rectTransform.anchoredPosition = new Vector2(0f, -115f);
        }

        public void Show()
        {
            EnsureBuilt();
            _canvas.gameObject.SetActive(true);
            SetProgress(0f, "加载中…");
        }

        public void Hide()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        public void SetProgress(float progress, string step = null)
        {
            EnsureBuilt();
            if (_barFill != null) _barFill.fillAmount = Mathf.Clamp01(progress);
            if (_percentText != null)
                _percentText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f)}%";
            if (step != null && _stepText != null) _stepText.text = step;
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            return image;
        }

        private static Text MakeText(Transform parent, string name, string text, int size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(900f, 90f);
            return label;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
