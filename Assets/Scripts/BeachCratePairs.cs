using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfallHaven.Environment
{
    // Move after player input and before the camera's LateUpdate.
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

        private readonly List<Pair> pairs = new List<Pair>(3);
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
            if (scene.path != "Assets/Scenes/Beach.unity") return;

            Transform course = null;
            CharacterController controller = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Beach_ObstacleCourse") course = root.transform;
                if (root.CompareTag("Player")) controller = root.GetComponent<CharacterController>();
            }
            if (!course || !controller || controller.GetComponent<BeachCratePairs>()) return;

            var motion = controller.gameObject.AddComponent<BeachCratePairs>();
            motion.player = controller;
            motion.AddPair(course, "Wooden Crate (10)", "Wooden Crate (20)");
            motion.AddPair(course, "Wooden Crate (6)", "Wooden Crate (8)");
            motion.AddPair(course, "Wooden_Crate_black_2 (1)", "Wooden_Crate_black_2 (2)");
        }

        private void AddPair(Transform course, string firstName, string secondName)
        {
            Transform first = course.Find(firstName);
            Transform second = course.Find(secondName);
            if (!first || !second) return;

            Vector3 axis = Vector3.ProjectOnPlane(second.position - first.position, Vector3.up);
            Transform carrier = new GameObject(firstName + " + " + secondName).transform;
            carrier.SetParent(course, false);

            // Identity local transform preserves the black crates' local shake / respawn positions.
            first.SetParent(carrier, false);
            second.SetParent(carrier, false);
            pairs.Add(new Pair { carrier = carrier, origin = carrier.position, direction = axis.normalized });
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.7f) return;
            footing = hit.collider;
            contactFrame = Time.frameCount;
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f || pairs.Count == 0) return;

            elapsed += Time.deltaTime;
            float offset = amplitude * Mathf.Sin(elapsed * (2f * Mathf.PI / cycleSeconds));
            bool riding = player.enabled && player.isGrounded && contactFrame == Time.frameCount &&
                          footing && footing.enabled && footing.gameObject.activeInHierarchy;
            Vector3 carry = Vector3.zero;
            foreach (Pair pair in pairs)
            {
                Vector3 next = pair.origin + pair.direction * offset;
                if (riding && footing.transform.IsChildOf(pair.carrier))
                    carry = next - pair.carrier.position;
                pair.carrier.position = next;
            }

            Physics.SyncTransforms();
            if (carry.sqrMagnitude > 0f)
                player.Move(carry + Vector3.down * (2f * Time.deltaTime));
        }
    }
}
