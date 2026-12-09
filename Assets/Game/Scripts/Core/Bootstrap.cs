using System;
using System.Collections;
using UnityEngine;
using FDSGAME.Data;
using FDSGAME.UI;
using FDSGAME.Weapons;

namespace FDSGAME.Core
{
    /// <summary>
    /// Boot scene entry point — the front-end flow:
    ///   1. Show the loading screen
    ///   2. Preload core data (weapon catalog; kana data is static)
    ///   3. Warm up the projectile pool so gameplay never allocates per shot
    ///   4. Hand over to the start screens: LOGIN → HOME
    ///   5. Only when the player taps 开始游戏 there, async-load the World
    ///      scene, feeding progress to the loading UI
    /// The world itself is built by WorldBootstrap in the World scene.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        public string worldSceneName = "World";
        public int projectilePoolWarmUp = 16;

        private LoadingScreen _loading;
        private StartScreen _start;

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

            _loading.SetProgress(1f, "准备完成…");
            yield return null;

            // Loading done → front-end screens (login, then home). The
            // World scene loads only from the home page's start button.
            _start = GetComponent<StartScreen>() ?? gameObject.AddComponent<StartScreen>();
            _start.OnStartGame += BeginWorldLoad;
            _loading.Hide();
            if (GameStartSettings.ReturnToHome)
            {
                GameStartSettings.ReturnToHome = false;
                _start.ShowHome();
            }
            else
            {
                _start.ShowLogin();
            }
        }

        private void BeginWorldLoad(string startingWeaponId)
        {
            GameStartSettings.StartingWeaponId = startingWeaponId;
            _start.Hide();
            _loading.Show();
            StartCoroutine(LoadWorld());
        }

        private IEnumerator LoadWorld()
        {
            _loading.SetProgress(0.35f, "正在前往小岛…");
            yield return SceneLoader.LoadSceneAsync(worldSceneName,
                p => _loading.SetProgress(0.35f + 0.65f * p, "正在前往小岛…"));
        }
    }
}
