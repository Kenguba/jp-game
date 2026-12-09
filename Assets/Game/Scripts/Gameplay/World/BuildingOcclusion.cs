using System.Collections.Generic;
using UnityEngine;

namespace FDSGAME.World
{
    /// <summary>
    /// City building registry shared by the camera systems (00009R):
    /// CityBuilder registers every building root with its fitted
    /// BoxCollider as it is placed. Two consumers:
    ///
    /// - Camera collision: CameraFollow sphere-casts its boom against
    ///   the registered colliders only (see IsBuildingCollider), so the
    ///   camera pulls in instead of clipping through facades, without
    ///   the cast ever hitting the player, monsters or props.
    ///
    /// - Occlusion fade: when a building stands between the camera and
    ///   the player, THAT building alone fades to FadeAlpha (0.35) so
    ///   the player stays visible, and fades back when the line clears.
    ///   Buildings normally share their prefab materials (one batch per
    ///   model); a fading building swaps only its own renderers to a
    ///   cached set of transparent clones and swaps back at full
    ///   opacity, so batching for every other building is untouched.
    ///   Monsters behind buildings are NOT faded — player only.
    /// </summary>
    public static class BuildingOcclusion
    {
        /// <summary>Opacity an occluding building fades to.</summary>
        public const float FadeAlpha = 0.35f;

        private const float FadeSpeed = 3.0f;      // alpha units per second
        private const float CastRadius = 0.45f;    // view-corridor thickness
        private const float OverlapRadius = 0.3f;  // camera-inside check

        private sealed class Entry
        {
            public Renderer[] Renderers;
            public Material[][] Shared;   // per renderer, per slot
            public Material[][] Clones;   // lazily built transparent copies
            public Color[][] BaseColors;  // clone colours at alpha 1
            public float Alpha = 1f;
            public bool Swapped;
            public bool Occluding;
        }

        private static readonly Dictionary<Collider, Entry> ByCollider =
            new Dictionary<Collider, Entry>();
        private static readonly List<Entry> Entries = new List<Entry>();
        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static readonly Collider[] Overlaps = new Collider[8];

        public static void Clear()
        {
            // The transparent clones are real Materials created with
            // new Material(...) in SwapToClones; dropping the entries
            // without destroying them leaks one material set per
            // building that ever faded, on every world rebuild.
            foreach (var entry in Entries)
            {
                if (entry.Clones == null) continue;
                foreach (var perRenderer in entry.Clones)
                    foreach (var mat in perRenderer)
                        if (mat != null) Object.Destroy(mat);
            }
            ByCollider.Clear();
            Entries.Clear();
        }

        /// <summary>Called by CityBuilder for every placed building.</summary>
        public static void Register(GameObject root, BoxCollider collider)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var entry = new Entry
            {
                Renderers = renderers,
                Shared = new Material[renderers.Length][],
            };
            for (var i = 0; i < renderers.Length; i++)
                entry.Shared[i] = renderers[i].sharedMaterials;
            ByCollider[collider] = entry;
            Entries.Add(entry);
        }

        public static bool IsBuildingCollider(Collider collider) =>
            collider != null && ByCollider.ContainsKey(collider);

        /// <summary>
        /// One occlusion pass: cast from the camera toward the player
        /// focus point, mark the buildings in the way, and advance every
        /// active fade. Called once per frame from CameraFollow.
        /// </summary>
        public static void Tick(Vector3 cameraPos, Vector3 focus, float deltaTime)
        {
            if (Entries.Count == 0) return;
            foreach (var entry in Entries) entry.Occluding = false;

            var toFocus = focus - cameraPos;
            var distance = toFocus.magnitude;
            if (distance > 0.05f)
            {
                var count = Physics.SphereCastNonAlloc(
                    cameraPos, CastRadius, toFocus / distance, Hits,
                    distance - 0.4f, ~0, QueryTriggerInteraction.Ignore);
                for (var i = 0; i < count; i++)
                    if (ByCollider.TryGetValue(Hits[i].collider, out var hit))
                        hit.Occluding = true;
            }

            // Camera ended up inside a building (teleport): fade it too,
            // the cast above cannot see a collider it starts inside.
            var overlaps = Physics.OverlapSphereNonAlloc(
                cameraPos, OverlapRadius, Overlaps, ~0,
                QueryTriggerInteraction.Ignore);
            for (var i = 0; i < overlaps; i++)
                if (ByCollider.TryGetValue(Overlaps[i], out var inside))
                    inside.Occluding = true;

            foreach (var entry in Entries)
            {
                var target = entry.Occluding ? FadeAlpha : 1f;
                if (Mathf.Approximately(entry.Alpha, target) &&
                    (target < 1f) == entry.Swapped)
                    continue;
                entry.Alpha = Mathf.MoveTowards(entry.Alpha, target,
                                                FadeSpeed * deltaTime);
                if (entry.Alpha < 1f && !entry.Swapped) SwapToClones(entry);
                ApplyAlpha(entry);
                if (entry.Alpha >= 1f && entry.Swapped) RestoreShared(entry);
            }
        }

        private static void SwapToClones(Entry entry)
        {
            if (entry.Clones == null)
            {
                entry.Clones = new Material[entry.Renderers.Length][];
                entry.BaseColors = new Color[entry.Renderers.Length][];
                for (var i = 0; i < entry.Renderers.Length; i++)
                {
                    var shared = entry.Shared[i];
                    var clones = new Material[shared.Length];
                    var colors = new Color[shared.Length];
                    for (var j = 0; j < shared.Length; j++)
                    {
                        var clone = new Material(shared[j]);
                        MakeTransparent(clone);
                        clones[j] = clone;
                        colors[j] = clone.HasProperty("_Color")
                            ? clone.color
                            : Color.white;
                    }
                    entry.Clones[i] = clones;
                    entry.BaseColors[i] = colors;
                }
            }
            for (var i = 0; i < entry.Renderers.Length; i++)
                entry.Renderers[i].sharedMaterials = entry.Clones[i];
            entry.Swapped = true;
        }

        private static void RestoreShared(Entry entry)
        {
            for (var i = 0; i < entry.Renderers.Length; i++)
                entry.Renderers[i].sharedMaterials = entry.Shared[i];
            entry.Swapped = false;
        }

        private static void ApplyAlpha(Entry entry)
        {
            if (!entry.Swapped) return;
            for (var i = 0; i < entry.Clones.Length; i++)
            {
                for (var j = 0; j < entry.Clones[i].Length; j++)
                {
                    var mat = entry.Clones[i][j];
                    if (!mat.HasProperty("_Color")) continue;
                    var c = entry.BaseColors[i][j];
                    c.a = entry.Alpha;
                    mat.color = c;
                }
            }
        }

        /// <summary>Standard-shader transparent mode, set on a clone.</summary>
        private static void MakeTransparent(Material mat)
        {
            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
            if (mat.HasProperty("_SrcBlend"))
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend"))
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
        }
    }
}
