using System.Collections;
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
    // Uses the baked NavMesh from JungleNavigation.
    public sealed class JungleHunt : MonoBehaviour
    {
        public CharacterController Player { get; private set; }
        public DeadlyWhiteTree[] Hideouts { get; private set; }
        private bool restarting;
        private readonly List<JunglePredator> hunters = new List<JunglePredator>(2);
        private readonly List<(CuttableTree tree, NavMeshObstacle obstacle)> gates = new List<(CuttableTree, NavMeshObstacle)>();
        private readonly List<(Vector3 center, float radius)> trunks = new List<(Vector3, float)>();
        private PlayerRespawn respawn;
        private AudioListener cameraListener;
        private Transform ears;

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
            AddTrunks(scene);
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
            if (hunters.Count == 0) return;
            respawn = Player.GetComponent<PlayerRespawn>();
            if (respawn) respawn.OnPlayerRespawned += ResetHunters;

            var camera = Camera.main;
            if (camera && camera.gameObject.scene == scene &&
                camera.TryGetComponent(out cameraListener) && cameraListener.enabled)
            {
                cameraListener.enabled = false;
                ears = new GameObject("Jungle Listener").transform;
                ears.SetParent(transform, false);
                PositionListener();
                ears.gameObject.AddComponent<AudioListener>();
            }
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
            hunters.Add(hunter);
        }

        private void PositionListener()
        {
            Bounds player = Player.bounds;
            ears.SetPositionAndRotation(player.center + Vector3.up * (player.extents.y * 0.45f),
                cameraListener.transform.rotation);
        }

        private void LateUpdate()
        {
            foreach (var hunter in hunters)
                if (hunter && hunter.isActiveAndEnabled) hunter.PrepareContactPose();
            if (hunters.Count == 2 && hunters[0] && hunters[1] &&
                hunters[0].isActiveAndEnabled && hunters[1].isActiveAndEnabled)
                hunters[0].SeparateFrom(hunters[1]);
            foreach (var hunter in hunters)
                if (hunter && hunter.isActiveAndEnabled) hunter.CheckBite();

            if (ears && Player && cameraListener) PositionListener();
            foreach (var gate in gates)
            {
                if (!gate.obstacle) continue;
                bool standing = gate.tree && gate.tree.isActiveAndEnabled && !gate.tree.IsCut;
                if (gate.obstacle.enabled != standing) gate.obstacle.enabled = standing;
            }
        }

        private void AddTrunks(Scene scene)
        {
            // Most forest prefabs have a trunk mesh and separate leaf meshes, with no physics collider.
            foreach (var root in scene.GetRootGameObjects())
            foreach (var tree in root.GetComponentsInChildren<Transform>())
            {
                var cut = tree.GetComponent<CuttableTree>();
                if (!cut && !tree.name.StartsWith("Tree_", System.StringComparison.OrdinalIgnoreCase) &&
                    !tree.GetComponent<DeadlyWhiteTree>() && !tree.GetComponent<TrapWhiteTree>()) continue;
                var trunk = tree.GetComponent<Renderer>();
                float radius = trunk ? Mathf.Clamp(trunk.bounds.size.y * 0.065f, 0.85f, 3.6f) : 1.5f;
                Vector3 center = tree.position + Vector3.up * 4f;
                if (cut)
                {
                    // Reuse the obstacle configured in the Inspector.
                    var obstacle = cut.GetComponent<NavMeshObstacle>();
                    if (!obstacle)
                    {
                        Debug.LogWarning("[Jungle Hunt] Missing NavMeshObstacle on " + tree.name, tree);
                        continue;
                    }
                    obstacle.carving = true;
                    obstacle.enabled = cut.isActiveAndEnabled && !cut.IsCut;
                    gates.Add((cut, obstacle));
                    continue;
                }
                trunks.Add((center, radius));
            }
        }

        public bool TrunkBlocks(Vector3 from, Vector3 to)
        {
            // Decorative trees have no collider for a physics ray to hit.
            Vector3 segment = Vector3.ProjectOnPlane(to - from, Vector3.up);
            float lengthSquared = Mathf.Max(0.001f, segment.sqrMagnitude);
            foreach (var trunk in trunks)
            {
                if (Mathf.Abs(from.y - trunk.center.y) > 10f) continue;
                Vector3 delta = Vector3.ProjectOnPlane(trunk.center - from, Vector3.up);
                float t = Mathf.Clamp01(Vector3.Dot(delta, segment) / lengthSquared);
                if ((delta - t * segment).sqrMagnitude < trunk.radius * trunk.radius) return true;
            }
            return false;
        }

        private void ResetHunters()
        {
            foreach (var hunter in hunters)
                if (hunter) hunter.ResetToStart();
        }

        public JunglePredator Other(JunglePredator current)
        {
            foreach (var hunter in hunters)
                if (hunter && hunter != current) return hunter;
            return null;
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
            foreach (var hunter in hunters)
                if (hunter) hunter.FinishAttack();
            var flow = FindFirstObjectByType<GameFlowManager>();
            if (flow) flow.ShowDefeat();
            else Time.timeScale = 0f;
            StartCoroutine(RestartAfterSound());
        }

        private IEnumerator RestartAfterSound()
        {
            // Audio runs in real time while gameplay is frozen. Both hits may have started together.
            while (hunters.Exists(hunter => hunter && hunter.AttackPlaying)) yield return null;
            yield return new WaitForSecondsRealtime(0.08f);
            Time.timeScale = 1f;
            GameSaveSystem.SetPendingSpawnPoint("JungleStart");
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private void OnDestroy()
        {
            if (respawn) respawn.OnPlayerRespawned -= ResetHunters;
            if (ears && cameraListener)
            {
                ears.gameObject.SetActive(false);
                cameraListener.enabled = true;
            }
        }
    }
}
