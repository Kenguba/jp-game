using UnityEngine;
using JpGame.Player;
using JpGame.UI;
using JpGame.Weapons;
using JpGame.World;
using JpGame.Monsters;

namespace JpGame.Core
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
            // World
            var worldGo = new GameObject("World");
            worldGo.AddComponent<WorldBuilder>();

            // Player
            var playerGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            playerGo.name = "Player";
            playerGo.tag = "Player";
            playerGo.transform.position = WorldBuilder.ZoneCenters[0] + Vector3.up;
            Destroy(playerGo.GetComponent<CapsuleCollider>());
            var controller = playerGo.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.center = Vector3.up;
            playerGo.AddComponent<PlayerController>();
            var attack = playerGo.AddComponent<PlayerAttack>();

            // Weapons: inventory with the starter set, controller equips #1.
            var inventory = playerGo.AddComponent<WeaponInventory>();
            inventory.AddStarters();
            var weaponController = playerGo.AddComponent<WeaponController>();
            weaponController.inventory = inventory;
            attack.weaponController = weaponController;

            // Camera
            var cameraGo = new GameObject("MainCamera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            var follow = cameraGo.AddComponent<CameraFollow>();
            follow.target = playerGo.transform;
            attack.worldCamera = camera;

            // Systems
            var systemsGo = new GameObject("Systems");
            systemsGo.AddComponent<GameManager>();
            var spawner = systemsGo.AddComponent<MonsterSpawner>();
            spawner.player = playerGo.transform;

            // HUD (texts are optional stubs; weapon UI binds here)
            var ui = systemsGo.AddComponent<UIManager>();
            ui.BindWeapons(weaponController);

            Debug.Log("[WorldBootstrap] jp-game world built: island, 3 zones, boss area, weapons ready.");
        }
    }
}
