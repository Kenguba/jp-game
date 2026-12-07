using System;
using System.Collections;
using UnityEngine;
using JpGame.Data;
using JpGame.UI;
using JpGame.Weapons;

namespace JpGame.Core
{
    /// <summary>
    /// Boot scene entry point — the loading flow:
    ///   1. Show the loading screen
    ///   2. Preload core data (weapon catalog; kana data is static)
    ///   3. Warm up the projectile pool so gameplay never allocates per shot
    ///   4. Async-load the World scene, feeding progress to the loading UI
    /// The world itself is built by WorldBootstrap in the World scene.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        public string worldSceneName = "World";
        public int projectilePoolWarmUp = 16;

        private LoadingScreen _loading;

        private IEnumerator Start()
        {
            _loading = GetComponent<LoadingScreen>() ?? gameObject.AddComponent<LoadingScreen>();
            _loading.Show();
            yield return null; // let the loading screen render first

            _loading.SetProgress(0.05f, "读取武器图鉴…");
            var weaponCount = WeaponCatalog.All.Count; // forces the catalog build
            Debug.Log($"[Bootstrap] weapon catalog preloaded: {weaponCount} weapons");
            yield return null;

            _loading.SetProgress(0.20f, "准备弹药池…");
            try { ProjectilePool.Create(projectilePoolWarmUp); }
            catch (Exception e) { Debug.LogException(e); } // optional warm-up: pool creates on demand
            yield return null;

            _loading.SetProgress(0.35f, "正在前往小岛…");
            yield return SceneLoader.LoadSceneAsync(worldSceneName,
                p => _loading.SetProgress(0.35f + 0.65f * p, "正在前往小岛…"));
        }
    }
}
