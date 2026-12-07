using UnityEngine;
using JpGame.Core;
using JpGame.Monsters;

namespace JpGame.Player
{
    /// <summary>
    /// Tap-to-attack: a tap raycasts into the world; tapping a monster shoots
    /// it. GameManager decides whether that monster carried the target kana.
    /// Correct kana kills the monster; a wrong monster survives and the
    /// player takes damage (handled in GameManager.ResolveHit).
    /// </summary>
    public class PlayerAttack : MonoBehaviour
    {
        public Camera worldCamera;
        public float maxTapDistance = 60f;
        public LayerMask monsterMask = ~0;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0))
                TryAttack(Input.mousePosition);
            // Touch input arrives as mouse events on Android with Unity's
            // default settings, so the path above covers taps too.
        }

        private void TryAttack(Vector3 screenPosition)
        {
            if (worldCamera == null) return;
            var ray = worldCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out var hit, maxTapDistance, monsterMask)) return;

            var monster = hit.collider.GetComponentInParent<Monster>();
            if (monster == null || !monster.IsAlive) return;

            var correct = GameManager.Instance.ResolveHit(monster.Kana);
            if (correct)
                monster.Die();
            else
                monster.OnSurvivedWrongHit();
        }
    }
}
