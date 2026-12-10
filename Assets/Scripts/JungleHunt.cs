using System.Collections.Generic;
using SunfallHaven.Interaction;
using SunfallHaven.Core;
using SunfallHaven.Respawn;
using SunfallHaven.Saving;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Environment
{
    // Owns the ground navigation data for this instance of Jungle_Work.
    public sealed class JungleHunt : MonoBehaviour
    {
        public CharacterController Player { get; private set; }
        public DeadlyWhiteTree[] Hideouts { get; private set; }
        private NavMeshData ground;
        private NavMeshDataInstance instance;
        private bool restarting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
        }

        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Jungle_Work") return;
            var owner = new GameObject("Jungle Hunt");
            SceneManager.MoveGameObjectToScene(owner, scene);
            owner.AddComponent<JungleHunt>();
        }

        private void Start()
        {
            Scene scene = gameObject.scene;
            Transform wolf = null, bear = null;
            var trees = new List<DeadlyWhiteTree>();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.CompareTag("Player")) Player = root.GetComponent<CharacterController>();
                if (root.name == "Wolfboss_A") wolf = root.transform;
                if (root.name == "Bear_4") bear = root.transform;
                trees.AddRange(root.GetComponentsInChildren<DeadlyWhiteTree>());
            }
            Hideouts = trees.ToArray();
            if (!Player || (!wolf && !bear)) return;
            Bounds bounds = new Bounds(Player.transform.position, Vector3.zero);
            foreach (var tree in trees) bounds.Encapsulate(tree.transform.position);
            if (wolf) bounds.Encapsulate(wolf.position);
            if (bear) bounds.Encapsulate(bear.position);
            foreach (var portal in FindObjectsByType<JunglePortal>(FindObjectsSortMode.None))
                if (portal.gameObject.scene == scene) bounds.Encapsulate(portal.transform.position);
            bounds.Expand(new Vector3(120, 100, 120));

            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<NavMeshBuildMarkup>(), sources);
            for (int i = sources.Count - 1; i >= 0; i--)
            {
                var item = sources[i];
                var col = item.component as Collider;
                // Terrain is added explicitly below; its source owner varies by import settings.
                if (item.shape == NavMeshBuildSourceShape.Terrain)
                {
                    sources.RemoveAt(i);
                    continue;
                }
                if (!col || col.gameObject.scene != scene || col.isTrigger ||
                    col.transform.IsChildOf(Player.transform) ||
                    (wolf && col.transform.IsChildOf(wolf)) || (bear && col.transform.IsChildOf(bear)))
                {
                    sources.RemoveAt(i);
                    continue;
                }
                if (IsCrate(col.transform) || col.GetComponentInParent<DeadlyWhiteTree>() ||
                    col.GetComponentInParent<TrapWhiteTree>() || col.GetComponentInParent<HazardZone>())
                {
                    item.area = 1; // These surfaces cannot be used as a path.
                    sources[i] = item;
                }
            }
            foreach (var terrain in FindObjectsByType<TerrainCollider>(FindObjectsSortMode.None))
            {
                if (terrain.gameObject.scene != scene || !terrain.enabled || !terrain.terrainData ||
                    !terrain.bounds.Intersects(bounds)) continue;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Terrain,
                    sourceObject = terrain.terrainData,
                    transform = terrain.transform.localToWorldMatrix,
                    area = 0
                });
            }
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 1.2f;
            settings.agentHeight = 2.8f;
            settings.agentClimb = 0.7f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.4f;
            ground = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (!ground)
            {
                Debug.LogError("[Jungle Hunt] Could not build ground navigation.", this);
                return;
            }
            instance = NavMesh.AddNavMeshData(ground);
            if (!Player.TryGetComponent<NavMeshObstacle>(out _))
            {
                var obstacle = Player.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Capsule;
                obstacle.center = Player.center;
                obstacle.height = Player.height;
                obstacle.radius = Player.radius;
                obstacle.carving = false;
            }
            if (wolf) AddHunter(wolf, true);
            if (bear) AddHunter(bear, false);
        }

        private void AddHunter(Transform model, bool wolf)
        {
            if (!NavMesh.SamplePosition(model.position, out var start, 24f, 1))
            {
                Debug.LogError("[Jungle Hunt] No walkable ground near " + model.name, model);
                return;
            }
            var driver = new GameObject(model.name + " Navigation");
            driver.transform.SetParent(transform, false);
            driver.transform.SetPositionAndRotation(start.position, model.rotation);
            model.SetParent(driver.transform, true);
            model.localPosition = Vector3.zero;
            var hunter = driver.AddComponent<JunglePredator>();
            hunter.Initialize(this, model, wolf);
        }

        public static bool IsCrate(Transform surface)
        {
            for (var part = surface; part; part = part.parent)
                if (part.name.IndexOf("Crate", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        public bool OnCrate()
        {
            Bounds b = Player.bounds;
            float radius = Mathf.Min(b.extents.x, b.extents.z) * 0.75f;
            Vector3 origin = new Vector3(b.center.x, b.min.y + radius + 0.35f, b.center.z);
            return Physics.SphereCast(origin, radius, Vector3.down, out var hit, 0.8f, ~0,
                QueryTriggerInteraction.Ignore) && IsCrate(hit.transform);
        }

        public void Caught()
        {
            if (restarting || SceneLoader.IsLoading || Time.timeScale <= 0) return;
            restarting = true;
            GameSaveSystem.SetPendingSpawnPoint("JungleStart");
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private void OnDestroy()
        {
            if (instance.valid) instance.Remove();
            if (ground) Destroy(ground);
        }
    }
}
