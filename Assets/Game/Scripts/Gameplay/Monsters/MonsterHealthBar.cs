using UnityEngine;

namespace FDSGAME.Monsters
{
    /// <summary>
    /// World-space health bar floating above a monster's head (every
    /// monster gets one). Two sprites — a dark track and a left-anchored
    /// fill — built once per monster from shared procedural 1x1 sprites:
    /// no image assets, no per-frame allocation, nothing pooled to
    /// manage because the bar lives and dies with its monster.
    /// The bar is a pure view of Monster's HP: Monster calls SetFraction
    /// the moment damage lands inside TakeDamage (and at spawn /
    /// respawn), so the bar can never diverge from the real HP. The
    /// only per-frame work is the billboard turn toward the camera —
    /// the same trick the kana label uses — plus a gentle distance
    /// scale so the bar stays readable at combat range without
    /// ballooning when the player stands nose to nose with a monster.
    /// Fill colour runs green → yellow → red as the fraction falls.
    /// </summary>
    public class MonsterHealthBar : MonoBehaviour
    {
        private static Sprite _centredSprite;
        private static Sprite _leftSprite;

        private Transform _fill;
        private SpriteRenderer _fillRenderer;
        private float _width;
        private float _shownFraction = -1f;

        private static void EnsureSprites()
        {
            if (_centredSprite != null) return;
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            var rect = new Rect(0f, 0f, 1f, 1f);
            _centredSprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 1f);
            _leftSprite = Sprite.Create(tex, rect, new Vector2(0f, 0.5f), 1f);
        }

        /// <summary>Builds the bar under the monster root at the given
        /// local height (just above the head). Boss bars are wider and
        /// taller so the big bodies read at a glance.</summary>
        public static MonsterHealthBar Attach(GameObject root, float topY, bool boss)
        {
            EnsureSprites();
            var barGo = new GameObject("HealthBar");
            barGo.transform.SetParent(root.transform, false);
            barGo.transform.localPosition = new Vector3(0f, topY, 0f);
            var bar = barGo.AddComponent<MonsterHealthBar>();
            bar._width = boss ? 2.0f : 1.15f;
            var height = boss ? 0.20f : 0.13f;

            var trackGo = new GameObject("Track");
            trackGo.transform.SetParent(barGo.transform, false);
            var track = trackGo.AddComponent<SpriteRenderer>();
            track.sprite = _centredSprite;
            track.color = new Color(0.04f, 0.05f, 0.08f, 0.85f);
            trackGo.transform.localScale =
                new Vector3(bar._width + 0.09f, height + 0.09f, 1f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barGo.transform, false);
            fillGo.transform.localPosition = new Vector3(-bar._width * 0.5f, 0f, 0f);
            bar._fill = fillGo.transform;
            bar._fillRenderer = fillGo.AddComponent<SpriteRenderer>();
            bar._fillRenderer.sprite = _leftSprite;
            bar._fillRenderer.sortingOrder = 1;
            bar._fill.localScale = new Vector3(bar._width, height, 1f);
            bar.SetFraction(1f);
            return bar;
        }

        /// <summary>Updates the fill length and colour. Called from
        /// Monster's damage path only — never polled.</summary>
        public void SetFraction(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (Mathf.Approximately(fraction, _shownFraction)) return;
            _shownFraction = fraction;
            var scale = _fill.localScale;
            scale.x = _width * fraction;
            _fill.localScale = scale;
            _fillRenderer.color = Color.HSVToRGB(fraction * 0.33f, 0.8f, 1f);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (camera == null) return;
            transform.rotation = camera.transform.rotation;
            var distance = Vector3.Distance(
                camera.transform.position, transform.position);
            var s = Mathf.Clamp(distance * 0.11f, 0.85f, 1.7f);
            transform.localScale = new Vector3(s, s, s);
        }
    }
}
