using System.Collections.Generic;
using UnityEngine;

namespace FDSGAME.Gameplay
{
    /// <summary>
    /// Runtime access to the imported CC0 model packs (Resources/Models).
    /// Everything the world builders and the character visuals place
    /// comes through here, so the asset paths live in exactly one file.
    ///
    /// Models are fitted by their measured mesh bounds, not by trusting
    /// each pack's authoring units: InstantiateFitted scales a model so
    /// its bind-pose height matches the requested metres, which makes
    /// the Kenney / KayKit / Quaternius packs line up in one world.
    /// </summary>
    public static class ModelLibrary
    {
        public const string KnightModel = "Models/Characters/Knight";
        public const string SkeletonWarriorModel = "Models/Monsters/KayKit/Skeleton_Warrior";
        public const string SkeletonRogueModel = "Models/Monsters/KayKit/Skeleton_Rogue";
        public const string SkeletonMageModel = "Models/Monsters/KayKit/Skeleton_Mage";
        public const string DemonModel = "Models/Monsters/Quaternius/Demon";
        public const string YetiModel = "Models/Monsters/Quaternius/Yeti";
        public const string GreenBlobModel = "Models/Monsters/Quaternius/GreenBlob";

        public static readonly string[] HouseModels =
        {
            "Models/Environment/Houses/building-type-a",
            "Models/Environment/Houses/building-type-b",
            "Models/Environment/Houses/building-type-c",
        };

        public static readonly string[] TreeModels =
        {
            "Models/Environment/Nature/tree_default",
            "Models/Environment/Nature/tree_cone",
            "Models/Environment/Nature/tree_detailed",
        };

        /// <summary>The Nature Kit has no pink sakura; its red-leaf fall
        /// tree stands in as the coloured variant on sakura spots.</summary>
        public const string SakuraTreeModel = "Models/Environment/Nature/tree_default_fall";

        public static readonly string[] RockModels =
        {
            "Models/Environment/Nature/rock_largeA",
            "Models/Environment/Nature/rock_largeB",
            "Models/Environment/Nature/rock_smallA",
        };

        /// <summary>Sh4rkDev Everyday NPCs (Humanoid, own Idle/Walk/Run
        /// clips in each file). The sample's third character (zombie) is
        /// deliberately not referenced anywhere.</summary>
        public const string OfficeWorkerModel = "Models/Characters/Npcs/NPC_OfficeWorker";
        public const string NurseModel = "Models/Characters/Npcs/NPC_Nurse";

        /// <summary>Modern-city building stock (Kobo town buildings,
        /// fitted by height in CityBuilder's layout table).</summary>
        public const string CityPrefix = "Models/Environment/City/";

        /// <summary>
        /// Visible in-hand model for a weapon id (WeaponVisual attaches
        /// it to the knight's hand slot): KayKit Adventurers props for
        /// 刀/斧头/弓， Polyfork's yari and tanegashima matchlock —
        /// converted from GLB to FBX — for 长枪/火枪. Ids without an
        /// entry have no model yet and simply show empty hands.
        /// </summary>
        public static string WeaponModelPath(string weaponId)
        {
            switch (weaponId)
            {
                case "dao": return "Models/Weapons/Sword";
                case "qiang_spear": return "Models/Weapons/Spear";
                case "fu": return "Models/Weapons/Axe";
                case "gong": return "Models/Weapons/Bow";
                case "huoqiang": return "Models/Weapons/Matchlock";
                default: return null;
            }
        }

        /// <summary>DPC sampler street props for the city district.</summary>
        public static readonly string[] CityPropModels =
        {
            "Models/Environment/City/JB_Vending_Red_On",
            "Models/Environment/City/JB_Capsule_Machine_Row",
            "Models/Environment/City/JB_Ticket_Machine",
            "Models/Environment/City/JB_Crossing_Signal_Left_Lit",
            "Models/Environment/City/JB_Pivot_Arm_Lowered",
            "Models/Environment/City/JB_Red_Postbox",
            "Models/Environment/City/JB_Transformer_Pole",
            "Models/Environment/City/JB_Ramen_Noren",
            "Models/Environment/City/JB_Maple_Late_Autumn",
            "Models/Environment/City/JS_Yard_Tree_Cherry",
        };

        /// <summary>Shared KayKit Rig_Medium animation files (Humanoid
        /// clips that retarget onto every KayKit-rigged body).</summary>
        public static readonly string[] RigMediumClips =
        {
            "Models/Animations/Rig_Medium_MovementBasic",
            "Models/Animations/Rig_Medium_General",
            "Models/Animations/Rig_Medium_CombatMelee",
        };

        private static readonly Dictionary<string, GameObject> Prefabs =
            new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Object[]> SubAssets =
            new Dictionary<string, Object[]>();

        public static GameObject LoadPrefab(string resourcePath)
        {
            if (Prefabs.TryGetValue(resourcePath, out var cached)) return cached;
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
                Debug.LogError($"[ModelLibrary] model not found in Resources: {resourcePath}");
            Prefabs[resourcePath] = prefab;
            return prefab;
        }

        public static Object[] LoadSubAssets(string resourcePath)
        {
            if (SubAssets.TryGetValue(resourcePath, out var cached)) return cached;
            var all = Resources.LoadAll(resourcePath);
            SubAssets[resourcePath] = all;
            return all;
        }

        /// <summary>The Avatar sub-asset of a rigged model, or null.</summary>
        public static Avatar LoadAvatar(string resourcePath)
        {
            foreach (var asset in LoadSubAssets(resourcePath))
                if (asset is Avatar avatar) return avatar;
            return null;
        }

        /// <summary>
        /// First clip whose name contains a fragment; fragments are tried
        /// in order across all given files, so callers pass the most
        /// specific name first ("Idle_A" before "Idle"). The T-Pose
        /// reference clips every KayKit file carries are never matched.
        /// </summary>
        public static AnimationClip FindClip(IEnumerable<string> resourcePaths, params string[] fragments)
        {
            foreach (var fragment in fragments)
            {
                foreach (var path in resourcePaths)
                {
                    foreach (var asset in LoadSubAssets(path))
                    {
                        var clip = asset as AnimationClip;
                        if (clip == null || clip.name.Contains("T-Pose")) continue;
                        if (clip.name.IndexOf(fragment, System.StringComparison.OrdinalIgnoreCase) >= 0)
                            return clip;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Instantiates a model and scales it so its measured height is
        /// targetHeight metres. fittedBounds receives the scaled bounds
        /// in the model's local space (for collider fitting).
        /// </summary>
        public static GameObject InstantiateFitted(string resourcePath, float targetHeight,
                                                   out Bounds fittedBounds)
        {
            fittedBounds = new Bounds();
            var prefab = LoadPrefab(resourcePath);
            if (prefab == null) return null;

            var instance = Object.Instantiate(prefab);
            instance.name = prefab.name;

            var raw = MeasureLocalBounds(instance);
            if (raw.size.y > 0.001f)
            {
                var scale = targetHeight / raw.size.y;
                instance.transform.localScale = Vector3.one * scale;
                fittedBounds = new Bounds(raw.center * scale, raw.size * scale);
            }
            return instance;
        }

        /// <summary>
        /// Bind-pose bounds of every mesh under the instance, expressed
        /// in the instance root's local space. The instance must be
        /// unscaled when this runs — true right after Instantiate.
        /// </summary>
        public static Bounds MeasureLocalBounds(GameObject instance)
        {
            var inverse = instance.transform.worldToLocalMatrix;
            var bounds = new Bounds();
            var first = true;

            void Encapsulate(Bounds meshBounds, Matrix4x4 toRoot)
            {
                var extents = meshBounds.extents;
                for (var x = -1; x <= 1; x += 2)
                for (var y = -1; y <= 1; y += 2)
                for (var z = -1; z <= 1; z += 2)
                {
                    var corner = toRoot.MultiplyPoint3x4(
                        meshBounds.center + Vector3.Scale(extents, new Vector3(x, y, z)));
                    if (first) { bounds = new Bounds(corner, Vector3.zero); first = false; }
                    else bounds.Encapsulate(corner);
                }
            }

            foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                Encapsulate(filter.sharedMesh.bounds,
                    inverse * filter.transform.localToWorldMatrix);
            }
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (renderer.sharedMesh == null) continue;
                Encapsulate(renderer.sharedMesh.bounds,
                    inverse * renderer.transform.localToWorldMatrix);
            }
            return bounds;
        }
    }
}
