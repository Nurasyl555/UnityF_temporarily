using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Environment
{
    [DefaultExecutionOrder(-100)]
    public sealed class BeachCratePairs : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float amplitude = 0.85f;
        [SerializeField, Min(0.1f)] private float cycleSeconds = 1.5f;

        private sealed class Pair
        {
            public Transform carrier;
            public Vector3 origin;
            public Vector3 direction;
        }

        private readonly List<Pair> pairs = new List<Pair>();
        private readonly HashSet<int> registeredScenes = new HashSet<int>();

        private CharacterController player;
        private Collider footing;
        private int contactFrame;
        private float elapsed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (!playerObject) return;

            CharacterController controller =
                playerObject.GetComponent<CharacterController>();

            if (!controller) return;

            BeachCratePairs motion =
                controller.GetComponent<BeachCratePairs>();

            if (!motion)
            {
                motion = controller.gameObject
                    .AddComponent<BeachCratePairs>();
            }

            motion.player = controller;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                motion.RegisterScene(SceneManager.GetSceneAt(i));
            }
        }

        private void RegisterScene(Scene scene)
        {
            if (!scene.isLoaded) return;

            if (scene.name != "Beach" &&
                scene.name != "Jungle_Work")
                return;

            if (registeredScenes.Contains(scene.handle))
                return;

            Transform course = null;

            // BEACH
            if (scene.name == "Beach")
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == "Beach_ObstacleCourse")
                        course = root.transform;
                }

                if (!course)
                {
                    Debug.LogWarning("Beach_ObstacleCourse not found");
                    return;
                }

                AddPair(course,
                    "Wooden Crate (10)",
                    "Wooden Crate (20)");

                AddPair(course,
                    "Wooden Crate (6)",
                    "Wooden Crate (8)");

                AddPair(course,
                    "Wooden_Crate_black_2 (1)",
                    "Wooden_Crate_black_2 (2)");
            }

            // JUNGLE
            if (scene.name == "Jungle_Work")
            {
                GameObject container =
                    new GameObject("Jungle_ObstacleCourse");

                SceneManager.MoveGameObjectToScene(container, scene);

                course = container.transform;

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == "Wooden Crate (13)" ||
                        root.name == "Wooden Crate (14)" ||
                        root.name == "Wooden Crate (15)" ||
                        root.name == "Wooden Crate (16)" ||
                        root.name == "Wooden_Crate_black_3 (5)" ||
                        root.name == "Wooden_Crate_black_3 (6)")
                    {
                        root.transform.SetParent(course, true);
                    }
                }

                AddPair(course,
                    "Wooden Crate (13)",
                    "Wooden Crate (14)");

                AddPair(course,
                    "Wooden Crate (15)",
                    "Wooden Crate (16)");

                AddPair(course,
                    "Wooden_Crate_black_3 (5)",
                    "Wooden_Crate_black_3 (6)");
            }

            registeredScenes.Add(scene.handle);
        }

        private void AddPair(
            Transform course,
            string firstName,
            string secondName)
        {
            Transform first = course.Find(firstName);
            Transform second = course.Find(secondName);

            if (!first || !second)
            {
                Debug.LogWarning(
                    "Crates not found: " +
                    firstName + " / " + secondName);

                return;
            }

            Vector3 axis = Vector3.ProjectOnPlane(
                second.position - first.position,
                Vector3.up
            );

            Transform carrier =
                new GameObject(
                    firstName + " + " + secondName
                ).transform;

            carrier.SetParent(course, false);

            first.SetParent(carrier, false);
            second.SetParent(carrier, false);

            pairs.Add(new Pair
            {
                carrier = carrier,
                origin = carrier.position,
                direction = axis.normalized
            });

            Debug.Log(
                "Moving pair added: " +
                firstName + " / " + secondName);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.7f) return;

            footing = hit.collider;
            contactFrame = Time.frameCount;
        }

        private void OnEnable()
        {
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        private void OnSceneUnloaded(Scene scene)
        {
            registeredScenes.Remove(scene.handle);

            pairs.RemoveAll(pair => !pair.carrier);
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f || pairs.Count == 0)
                return;

            if (!player) return;

            elapsed += Time.deltaTime;

            float offset = amplitude * Mathf.Sin(
                elapsed * (2f * Mathf.PI / cycleSeconds)
            );

            bool riding = player.enabled &&
                          player.isGrounded &&
                          contactFrame == Time.frameCount &&
                          footing &&
                          footing.enabled &&
                          footing.gameObject.activeInHierarchy;

            Vector3 carry = Vector3.zero;

            foreach (Pair pair in pairs)
            {
                if (!pair.carrier) continue;

                Vector3 next =
                    pair.origin + pair.direction * offset;

                if (riding &&
                    footing.transform.IsChildOf(pair.carrier))
                {
                    carry = next - pair.carrier.position;
                }

                pair.carrier.position = next;
            }

            Physics.SyncTransforms();

            if (carry.sqrMagnitude > 0f)
            {
                player.Move(
                    carry + Vector3.down * (2f * Time.deltaTime)
                );
            }
        }
    }
}