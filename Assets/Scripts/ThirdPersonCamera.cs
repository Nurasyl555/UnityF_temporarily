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

        private CharacterController playerController;
        private float followHeight;
        private float groundedHeight;
        private Vector3 lastTargetPosition;
        private bool hasFollowHeight;
        private float orbitDistance = -1f;
        private float orbitVelocity;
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
                playerController = target.GetComponent<CharacterController>();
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
            pivot.y = GetFollowHeight(pivot.y, playerScale);
            Vector3 desiredPosition = pivot - rotation * Vector3.forward * (distance * playerScale);

            Vector3 finalPosition = ResolveCameraCollision(pivot, desiredPosition);
            transform.SetPositionAndRotation(finalPosition, rotation);
        }

        private float GetFollowHeight(float targetHeight, float scale)
        {
            Vector3 position = target.position;
            bool reset = !hasFollowHeight || Vector3.Distance(position, lastTargetPosition) > 4f * scale;
            lastTargetPosition = position;
            if (reset || playerController == null)
            {
                hasFollowHeight = true;
                groundedHeight = followHeight = targetHeight;
                return followHeight;
            }

            if (playerController.isGrounded)
                groundedHeight = targetHeight;

            // Keep the camera level through a normal jump but follow long falls and high ledges.
            float margin = Mathf.Min(1.5f, scale);
            float desiredHeight = Mathf.Clamp(groundedHeight, targetHeight - margin, targetHeight + margin);
            followHeight = Mathf.Lerp(followHeight, desiredHeight, 1f - Mathf.Exp(-10f * Time.deltaTime));
            return followHeight;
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

            float availableDistance = Mathf.Max(0.4f, closestDistance);
            if (orbitDistance < 0f || availableDistance <= orbitDistance)
            {
                orbitDistance = availableDistance;
                orbitVelocity = 0f;
            }
            else if (playerController == null || playerController.isGrounded)
            {
                orbitDistance = Mathf.SmoothDamp(orbitDistance, availableDistance, ref orbitVelocity, 0.35f);
            }
            else
            {
                // Keep the current framing when a jump clears a crate or another obstacle.
                orbitVelocity = 0f;
            }

            return pivot + direction.normalized * orbitDistance;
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
