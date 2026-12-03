using SunfallHaven.Saving;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfallHaven.CameraControl
{
    /// <summary>
    /// Free-look third-person orbit camera using the new Input System mouse delta.
    /// Automatically finds the Player by tag if Target is left unassigned.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Drag Player here (or leave empty to auto-find tag 'Player')")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);

        [Header("Orbit Settings")]
        [SerializeField] private float distance = 4.5f;
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 65f;

        [Header("Collision")]
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private LayerMask collisionLayers = ~0;

        private float yaw;
        private float pitch = 15f;
        private SunfallHaven.Core.GameFlowManager flowManager;

        private void Start()
        {
            mouseSensitivity = GameSaveSystem.LoadMouseSensitivity(mouseSensitivity);

            if (target == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    target = playerObj.transform;
                }
            }

            if (target != null)
            {
                yaw = target.eulerAngles.y;
            }

            LockCursor(true);
        }

        private void Update()
        {
            if (flowManager == null)
            {
                flowManager = FindFirstObjectByType<SunfallHaven.Core.GameFlowManager>();
            }

            if (Time.timeScale <= 0f)
            {
                if (Cursor.lockState != CursorLockMode.None)
                {
                    LockCursor(false);
                }
                return;
            }

            if (flowManager == null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                LockCursor(false);
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                LockCursor(true);
            }
        }

        private void LateUpdate()
        {
            if (target == null || Time.timeScale <= 0f)
            {
                return;
            }

            if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                yaw += delta.x * mouseSensitivity;
                pitch -= delta.y * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            float playerScale = Mathf.Abs(target.lossyScale.y);
            Vector3 pivot = target.position + targetOffset * playerScale;
            Vector3 desiredPosition = pivot - rotation * Vector3.forward * (distance * playerScale);

            Vector3 finalPosition = ResolveCameraCollision(pivot, desiredPosition);
            transform.SetPositionAndRotation(finalPosition, rotation);
        }

        private Vector3 ResolveCameraCollision(Vector3 pivot, Vector3 desiredPosition)
        {
            Vector3 direction = desiredPosition - pivot;
            float maxDistance = direction.magnitude;
            if (maxDistance <= 0.001f)
            {
                return desiredPosition;
            }

            RaycastHit[] hits = Physics.SphereCastAll(
                pivot,
                collisionRadius,
                direction.normalized,
                maxDistance,
                collisionLayers,
                QueryTriggerInteraction.Ignore
            );

            float closestDistance = maxDistance;
            foreach (RaycastHit hit in hits)
            {
                if (hit.transform == target || hit.transform.IsChildOf(target))
                {
                    continue;
                }

                if (hit.distance < closestDistance)
                {
                    closestDistance = hit.distance;
                }
            }

            return pivot + direction.normalized * Mathf.Max(0.4f, closestDistance);
        }

        public void SetMouseSensitivity(float sensitivity)
        {
            mouseSensitivity = Mathf.Clamp(sensitivity, 0.02f, 1.0f);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
