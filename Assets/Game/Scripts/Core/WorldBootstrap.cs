using System;
using UnityEngine;
using UnityEngine.EventSystems;
using FDSGAME.Gameplay;
using FDSGAME.Player;
using FDSGAME.UI;
using FDSGAME.Weapons;
using FDSGAME.World;
using FDSGAME.Monsters;
using FDSGAME.Npcs;

namespace FDSGAME.Core
{
    /// <summary>
    /// World scene entry point (loaded by Bootstrap's loading flow): builds
    /// the whole V1 game procedurally — island, player with weapon system,
    /// camera, spawner, HUD — and wires everything together. This is the
    /// runtime assembly; the scene itself only holds this one component.
    /// </summary>
    public class WorldBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            // World: built in logged stages. A stage that throws on
            // device is reported with its full stack (LogException) and
            // the later stages — and the player/camera below — still
            // run, so a build failure can never freeze silently again.
            var worldGo = new GameObject("World");
            var builder = worldGo.AddComponent<WorldBuilder>();
            Stage("ground+path", builder.BuildGround);
            Stage("zones+boss", builder.BuildZones);
            Stage("environment", builder.BuildEnvironment);
            Stage("city", builder.BuildCity);
            Stage("city-npcs", () => CityNpc.Populate(worldGo.transform, CityBuilder.SidewalkLoop));
            Stage("sunlight", BuildSunlight);

            // Player: a bare root carries the controller components;
            // the visible body is the KayKit Knight that PlayerVisual
            // dresses onto it below (no more primitive capsule).
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = WorldBuilder.ZoneCenters[0] + Vector3.up;
            var controller = playerGo.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.center = Vector3.zero;
            var playerController = playerGo.AddComponent<PlayerController>();
            var attack = playerGo.AddComponent<PlayerAttack>();

            // Weapons: inventory with the starter set, controller equips #1.
            var inventory = playerGo.AddComponent<WeaponInventory>();
            inventory.AddStarters();
            var weaponController = playerGo.AddComponent<WeaponController>();
            weaponController.inventory = inventory;
            attack.weaponController = weaponController;
            var skills = playerGo.AddComponent<SkillController>();
            playerGo.AddComponent<PlayerVisual>().Init(weaponController);

            // Home-page choice: if the player picked a starting weapon in
            // the backpack, equip it now. WeaponController.Start only
            // equips slot 0 when nothing is equipped yet, so this wins.
            var startId = GameStartSettings.StartingWeaponId;
            if (!string.IsNullOrEmpty(startId)) weaponController.Equip(startId);

            // Camera: start at the follow position instead of the world
            // origin, so the first rendered frame is already framed on
            // the player even before CameraFollow's first LateUpdate.
            var cameraGo = new GameObject("MainCamera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
            var follow = cameraGo.AddComponent<CameraFollow>();
            follow.target = playerGo.transform;
            cameraGo.transform.position = playerGo.transform.position + follow.offset;
            cameraGo.transform.LookAt(playerGo.transform.position);
            attack.worldCamera = camera;

            // Systems
            var systemsGo = new GameObject("Systems");
            systemsGo.AddComponent<GameManager>();
            systemsGo.AddComponent<HitFeedback>();
            var spawner = systemsGo.AddComponent<MonsterSpawner>();
            spawner.player = playerGo.transform;
            if (builder.BossTrigger != null) builder.BossTrigger.spawner = spawner;

            EnsureEventSystem();

            // HUD (code-built Canvas; fan cluster, joystick & map bind here)
            var ui = systemsGo.AddComponent<UIManager>();
            ui.BindWeapons(weaponController);
            ui.BindAttack(attack);
            ui.BindSkills(skills);
            ui.BindMap(playerGo.transform);
            ui.BindCamera(follow);
            if (ui.Joystick != null) playerController.joystick = ui.Joystick;

            Debug.Log("[WorldBootstrap] jp-game world built: island, 3 zones, boss area, weapons ready.");
        }

        private static void Stage(string name, Action action)
        {
            try
            {
                action();
                Debug.Log($"[WorldBootstrap] stage ok: {name}");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// Creates the scene's EventSystem (+ StandaloneInputModule)
        /// if none exists. Nothing else in the project creates one, and
        /// without it uGUI controls receive no input on device.
        /// </summary>
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        /// <summary>
        /// The world's sun. Neither World.unity nor any script provided
        /// a light, so the island was lit by dim ambient alone; one
        /// directional light, angled like late morning, fixes that.
        /// </summary>
        private static void BuildSunlight()
        {
            var go = new GameObject("Sun");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
    }
}
