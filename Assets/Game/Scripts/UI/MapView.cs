using UnityEngine;
using UnityEngine.UI;
using FDSGAME.Npcs;
using FDSGAME.World;

namespace FDSGAME.UI
{
    /// <summary>
    /// Island map (00006R): a compact minimap in the HUD's top-right
    /// corner and a full-screen map behind it. Both are drawn by manual
    /// projection — world (x, z) mapped linearly into the panel — so no
    /// second camera or render texture is involved. The minimap shows
    /// the island, the city slab, zone squares, landmark dots (city
    /// landmarks + kana zones + boss), NPC dots and a player arrow that
    /// rotates with the player's facing. Tapping the minimap opens the
    /// full map with text labels; the close button (or the minimap
    /// again) dismisses it. While the full map is open it counts as a
    /// modal for attack input, like the other HUD panels.
    /// </summary>
    public class MapView : MonoBehaviour
    {
        // World bounds covered by the map: x -62..62, z -80..62.
        private const float MinX = -62f, MaxX = 62f, MinZ = -80f, MaxZ = 62f;

        private Transform _player;
        private Sprite _frameSprite;
        private RectTransform _miniRoot;
        private RectTransform _miniArrow;
        private RectTransform[] _miniNpcDots;
        private GameObject _fullRoot;
        private RectTransform _fullPanel;
        private RectTransform _fullArrow;
        private RectTransform[] _fullNpcDots;

        public bool IsOpen => _fullRoot != null && _fullRoot.activeSelf;

        public void Bind(Transform player)
        {
            _player = player;
        }

        public void ToggleFull()
        {
            if (_fullRoot != null) _fullRoot.SetActive(!_fullRoot.activeSelf);
        }

        private void LateUpdate()
        {
            if (_player == null) return;
            UpdateSide(_miniRoot, _miniArrow, _miniNpcDots);
            if (IsOpen) UpdateSide(_fullPanel, _fullArrow, _fullNpcDots);
        }

        private void UpdateSide(RectTransform panel, RectTransform arrow,
            RectTransform[] npcDots)
        {
            if (panel == null || arrow == null) return;
            var size = panel.rect.size;
            arrow.anchoredPosition = Project(_player.position, size);
            arrow.localRotation = Quaternion.Euler(0f, 0f, -_player.eulerAngles.y);
            if (npcDots == null) return;
            for (var i = 0; i < npcDots.Length; i++)
            {
                var dot = npcDots[i];
                if (dot == null) continue;
                var active = i < CityNpc.Active.Count;
                dot.gameObject.SetActive(active);
                if (active)
                    dot.anchoredPosition = Project(CityNpc.Active[i].transform.position, size);
            }
        }

        private static Vector2 Project(Vector3 world, Vector2 size)
        {
            var u = (world.x - MinX) / (MaxX - MinX);
            var v = (world.z - MinZ) / (MaxZ - MinZ);
            return new Vector2((u - 0.5f) * size.x, (v - 0.5f) * size.y);
        }

        // ---- construction (called by UIManager) ---------------------------

        public static MapView Build(Transform hudParent, System.Action onOpenChanged,
            Sprite frameSprite = null)
        {
            var host = new GameObject("MapView");
            host.transform.SetParent(hudParent, false);
            var view = host.AddComponent<MapView>();
            view._frameSprite = frameSprite;
            view._miniRoot = view.BuildPanel(hudParent, "MiniMap",
                new Vector2(1f, 1f), new Vector2(-28f, -104f), new Vector2(230f, 230f),
                true, out view._miniArrow, out view._miniNpcDots, false);
            view._miniRoot.GetComponent<Button>().onClick.AddListener(() =>
            {
                view.ToggleFull();
                onOpenChanged?.Invoke();
            });
            view._fullRoot = view.BuildFullMap(hudParent, onOpenChanged);
            return view;
        }

        private GameObject BuildFullMap(Transform parent, System.Action onOpenChanged)
        {
            var root = new GameObject("FullMap");
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var shade = root.AddComponent<Image>();
            shade.color = new Color(0.02f, 0.03f, 0.05f, 0.92f);

            _fullPanel = BuildPanel(root.transform, "FullMapPanel",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 860f),
                false, out _fullArrow, out _fullNpcDots, true);

            var close = MakeButton(root.transform, "✕", new Vector2(64f, 64f), 34,
                new Color(0.85f, 0.3f, 0.3f, 0.95f), Color.white);
            var crt = (RectTransform)close.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(-24f, -24f);
            close.onClick.AddListener(() =>
            {
                ToggleFull();
                onOpenChanged?.Invoke();
            });

            var title = MakeLabel(root.transform, "小岛地图", 40, Color.white,
                TextAnchor.MiddleLeft);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(28f, -20f);
            trt.sizeDelta = new Vector2(400f, 56f);

            root.SetActive(false);
            return root;
        }

        /// <summary>Draws one map panel: background, island + city
        /// rectangles, zone squares, landmark dots (+ labels on the full
        /// map), NPC dots and the player arrow.</summary>
        private RectTransform BuildPanel(Transform parent, string name,
            Vector2 anchor, Vector2 position, Vector2 size, bool tappable,
            out RectTransform arrow, out RectTransform[] npcDots, bool labels)
        {
            var rootGo = new GameObject(name);
            rootGo.transform.SetParent(parent, false);
            var root = rootGo.AddComponent<RectTransform>();
            root.anchorMin = root.anchorMax = anchor;
            root.pivot = anchor;
            root.anchoredPosition = position;
            root.sizeDelta = size;
            var bg = rootGo.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.09f, 0.12f, 0.88f);
            if (tappable) rootGo.AddComponent<Button>();

            Rect(Vector2.zero, size, new Color(0.16f, 0.35f, 0.2f, 0.9f));   // island
            Rect(CenterOf(new Vector3(0f, 0f, -57f)), new Vector2(
                    size.x * 124f / (MaxX - MinX), size.y * 46f / (MaxZ - MinZ)),
                new Color(0.32f, 0.33f, 0.36f, 0.95f));                     // city slab

            foreach (var zone in WorldBuilder.ZoneCenters)
                Rect(CenterOf(zone), size * 0.09f, new Color(0.95f, 0.75f, 0.25f, 0.35f));
            Rect(CenterOf(WorldBuilder.BossCenter), size * 0.11f,
                new Color(0.85f, 0.25f, 0.25f, 0.4f));

            foreach (var landmark in CityBuilder.Landmarks)
                Dot(CenterOf(landmark.Position), 12f, new Color(1f, 0.85f, 0.3f, 1f),
                    labels ? landmark.Name : null);
            Dot(CenterOf(WorldBuilder.BossCenter), 12f,
                new Color(1f, 0.35f, 0.35f, 1f), labels ? "Boss" : null);

            npcDots = new RectTransform[8];
            for (var i = 0; i < npcDots.Length; i++)
                npcDots[i] = Dot(Vector2.zero, 9f, new Color(0.4f, 0.9f, 1f, 1f), null);

            arrow = BuildArrow();

            // Chamfered neon frame (the HUD's shared panel rim) on
            // top of the map contents, so the panel reads as part of
            // the same tech language instead of a plain square.
            if (_frameSprite != null)
            {
                var frameGo = new GameObject("Frame");
                frameGo.transform.SetParent(root, false);
                var frt = frameGo.AddComponent<RectTransform>();
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.offsetMin = Vector2.zero;
                frt.offsetMax = Vector2.zero;
                var fimg = frameGo.AddComponent<Image>();
                fimg.sprite = _frameSprite;
                fimg.type = Image.Type.Sliced;
                fimg.color = new Color(0.30f, 0.88f, 1.00f, 0.95f);
                fimg.raycastTarget = false;
            }
            return root;

            RectTransform Rect(Vector2 center, Vector2 rectSize, Color color)
            {
                var go = new GameObject("MapRect");
                go.transform.SetParent(root, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = center;
                rt.sizeDelta = rectSize;
                var img = go.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = false;
                return rt;
            }

            RectTransform Dot(Vector2 center, float dotSize, Color color, string label)
            {
                var rt = Rect(center, new Vector2(dotSize, dotSize), color);
                if (label == null) return rt;
                var text = MakeLabel(rt, label, 22, Color.white, TextAnchor.MiddleLeft);
                var trt = (RectTransform)text.transform;
                trt.anchorMin = new Vector2(1f, 0.5f);
                trt.anchorMax = new Vector2(1f, 0.5f);
                trt.pivot = new Vector2(0f, 0.5f);
                trt.anchoredPosition = new Vector2(8f, 0f);
                trt.sizeDelta = new Vector2(120f, 28f);
                return rt;
            }

            RectTransform BuildArrow()
            {
                var container = Rect(Vector2.zero, new Vector2(26f, 26f),
                    new Color(0f, 0f, 0f, 0f));
                var nose = new GameObject("ArrowNose");
                nose.transform.SetParent(container, false);
                var nrt = nose.AddComponent<RectTransform>();
                nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
                nrt.pivot = new Vector2(0.5f, 0.5f);
                nrt.anchoredPosition = new Vector2(0f, 9f);
                nrt.sizeDelta = new Vector2(6f, 14f);
                var nimg = nose.AddComponent<Image>();
                nimg.color = Color.white;
                nimg.raycastTarget = false;
                var core = Rect(Vector2.zero, new Vector2(12f, 12f), Color.white);
                core.SetParent(container, false);
                core.anchoredPosition = Vector2.zero;
                return container;
            }

            Vector2 CenterOf(Vector3 world) => Project(world, size);
        }

        // ---- small UI helpers (same pattern as UIManager) -----------------

        private static Text MakeLabel(Transform parent, string text, int size,
            Color color, TextAnchor alignment)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = color;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.raycastTarget = false;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            return label;
        }

        private static Button MakeButton(Transform parent, string text,
            Vector2 size, int fontSize, Color color, Color textColor)
        {
            var go = new GameObject("Button");
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var label = MakeLabel(go.transform, text, fontSize, textColor,
                TextAnchor.MiddleCenter);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            return button;
        }
    }
}
