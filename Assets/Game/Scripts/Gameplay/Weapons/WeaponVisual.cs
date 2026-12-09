using UnityEngine;
using FDSGAME.Gameplay;

namespace FDSGAME.Weapons
{
    /// <summary>
    /// The visible in-hand model of one weapon instance. Until 00007R
    /// weapons were pure data + behaviour: switching changed the HUD
    /// numbers while the player's hands stayed empty. WeaponController
    /// attaches one of these per created instance; the model rides
    /// under the weapon's own GameObject, which sits on the knight's
    /// real hand-slot bone (PlayerVisual replaces WeaponController's
    /// placeholder anchor with it), so the existing OnEquip /
    /// OnUnequip SetActive toggle shows and hides the model with the
    /// weapon — no parallel visibility logic.
    ///
    /// KayKit props are authored grip-at-origin for exactly this bone,
    /// so the local transform is identity; the two converted Polyfork
    /// pieces are origin-centred, which is their natural grip point.
    /// Scale is normalised by the model's longest measured axis, so
    /// each pack's authoring units cancel out and every weapon lands
    /// at its intended real-world length.
    ///
    /// One exception (00008R): the converted yari's long axis is the
    /// FBX's X (verified from the geometry: shaft along X, blade flare
    /// at the +X end), while the hand-slot grip axis the KayKit props
    /// use is +Y. Attached unrotated, the spear lay across the grip —
    /// half of it hidden behind the knight, head never presented. It
    /// is rolled 90° about Z so +X (the head) points along +Y, exactly
    /// where the sword's blade points.
    /// </summary>
    public class WeaponVisual : MonoBehaviour
    {
        /// <summary>Intended in-hand length (m) of each modelled weapon.</summary>
        private static float TargetLength(string weaponId)
        {
            switch (weaponId)
            {
                case "qiang_spear": return 2.35f;
                case "gong": return 1.40f;
                case "huoqiang": return 1.32f;
                case "dao": return 1.05f;
                case "fu": return 0.90f;
                default: return 1.0f;
            }
        }

        public static void Attach(WeaponBase weapon)
        {
            var path = ModelLibrary.WeaponModelPath(weapon.Definition.id);
            if (path == null) return;
            var prefab = ModelLibrary.LoadPrefab(path);
            if (prefab == null) return;

            var model = Instantiate(prefab);
            model.name = prefab.name + "Model";
            var raw = ModelLibrary.MeasureLocalBounds(model);
            var longest = Mathf.Max(raw.size.x, Mathf.Max(raw.size.y, raw.size.z));

            model.transform.SetParent(weapon.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = weapon.Definition.id == "qiang_spear"
                ? Quaternion.Euler(0f, 0f, 90f)
                : Quaternion.identity;
            // The hand bone inherits the knight's fitted scale; divide
            // it out so TargetLength is in world metres.
            var boneScale = Mathf.Max(0.0001f, weapon.transform.lossyScale.x);
            if (longest > 0.001f)
                model.transform.localScale = Vector3.one *
                    (TargetLength(weapon.Definition.id) / (longest * boneScale));

            weapon.gameObject.AddComponent<WeaponVisual>();
        }
    }
}
