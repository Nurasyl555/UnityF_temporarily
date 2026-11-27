using System;
using SunfallHaven.Player;
using UnityEngine;

namespace SunfallHaven.Respawn
{
    /// <summary>
    /// Tracks the latest safe checkpoint and instantly respawns the Player on Hazard contact or falling out of bounds.
    /// Uses direct Physics overlap checks so CharacterController never misses trigger hazards without a Rigidbody.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerRespawn : MonoBehaviour
    {
        [Header("Safety & Detection")]
        [SerializeField] private float fallThresholdY = -15f;
        [SerializeField] private float respawnCooldown = 0.35f;
        [SerializeField] private LayerMask hazardLayers = ~0;

        [Header("Debug UI")]
        [SerializeField] private bool showDebugRespawnBanner = true;

        public event Action<Vector3> OnCheckpointUpdated;
        public event Action OnPlayerRespawned;

        private CharacterController controller;
        private PlayerController playerController;
        private Vector3 checkpointPosition;
        private Quaternion checkpointRotation;
        private float lastRespawnTime = -10f;
        private float respawnBannerTimer;
        private GUIStyle bannerStyle;
        private readonly Collider[] overlapBuffer = new Collider[16];

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            playerController = GetComponent<PlayerController>();
        }

        private void Start()
        {
            checkpointPosition = transform.position;
            checkpointRotation = transform.rotation;
        }

        private void Update()
        {
            if (respawnBannerTimer > 0f)
            {
                respawnBannerTimer -= Time.deltaTime;
            }

            if (Time.time - lastRespawnTime < respawnCooldown)
            {
                return;
            }

            if (transform.position.y < fallThresholdY || IsTouchingHazard())
            {
                Respawn();
            }
        }

        public void SetCheckpoint(Vector3 position, Quaternion rotation)
        {
            checkpointPosition = position;
            checkpointRotation = rotation;
            Debug.Log($"[Checkpoint] Saved at {position}");
            OnCheckpointUpdated?.Invoke(position);
        }

        public void Respawn()
        {
            if (Time.time - lastRespawnTime < respawnCooldown)
            {
                return;
            }

            lastRespawnTime = Time.time;

            controller.enabled = false;
            transform.SetPositionAndRotation(checkpointPosition, checkpointRotation);
            Physics.SyncTransforms();
            controller.enabled = true;

            if (playerController != null)
            {
                playerController.ResetVerticalVelocity();
            }

            respawnBannerTimer = 1.5f;
            Debug.Log($"[Respawn] Player returned to {checkpointPosition}");
            OnPlayerRespawned?.Invoke();
        }

        private bool IsTouchingHazard()
        {
            float radius = controller != null ? controller.radius : 0.35f;
            float height = controller != null ? controller.height : 1.8f;
            Vector3 center = transform.position + (controller != null ? controller.center : new Vector3(0f, 0.9f, 0f));

            float halfSegment = Mathf.Max(0f, (height * 0.5f) - radius);
            Vector3 bottom = center - Vector3.up * halfSegment;
            Vector3 top = center + Vector3.up * halfSegment;

            int hitCount = Physics.OverlapCapsuleNonAlloc(
                bottom,
                top,
                radius + 0.05f,
                overlapBuffer,
                hazardLayers,
                QueryTriggerInteraction.Collide
            );

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null || col.transform == transform || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (col.CompareTag("Hazard") || col.GetComponentInParent<HazardZone>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.collider.CompareTag("Hazard") || hit.collider.GetComponentInParent<HazardZone>() != null)
            {
                Respawn();
            }
        }

        private void OnGUI()
        {
            if (!showDebugRespawnBanner || respawnBannerTimer <= 0f)
            {
                return;
            }

            if (bannerStyle == null)
            {
                bannerStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 24,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                bannerStyle.normal.textColor = new Color(1f, 0.45f, 0.45f);
            }

            Rect rect = new Rect((Screen.width - 240f) * 0.5f, 40f, 240f, 46f);
            GUI.Box(rect, "RESPAWN!", bannerStyle);
        }
    }
}
