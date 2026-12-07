using UnityEngine;
using JpGame.Player;
using JpGame.UI;
using JpGame.World;
using JpGame.Monsters;

namespace JpGame.Core
{
    /// <summary>
    /// Runtime bootstrap: builds the whole V1 game from an empty Boot scene so
    /// the scaffold needs no hand-authored scene content. Creates the world,
    /// player, camera, spawner, HUD hooks, and GameManager, then wires them.
    /// In the editor this is also how the Boot scene is assembled: add one
    /// empty GameObject with this component and press Play.
    /// </summary>
    public class Bootstrap : MonoBehaviour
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
            var playerController = playerGo.AddComponent<PlayerController>();
            playerGo.AddComponent<PlayerAttack>();

            // Camera
            var cameraGo = new GameObject("MainCamera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            var follow = cameraGo.AddComponent<CameraFollow>();
            follow.target = playerGo.transform;
            playerGo.GetComponent<PlayerAttack>().worldCamera = camera;

            // Systems
            var systemsGo = new GameObject("Systems");
            systemsGo.AddComponent<GameManager>();
            var spawner = systemsGo.AddComponent<MonsterSpawner>();
            spawner.player = playerGo.transform;

            // HUD (texts are bound in the Boot scene Canvas; stubs are safe null)
            systemsGo.AddComponent<UIManager>();

            Debug.Log("[Bootstrap] jp-game world built: island, 3 zones, boss area.");
        }
    }
}
