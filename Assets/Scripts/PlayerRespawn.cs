using System;
using SunfallHaven.Player;
using SunfallHaven.Saving;
using UnityEngine;

namespace SunfallHaven.Respawn
{
    /// <summary>
    /// Tracks the latest safe checkpoint and handles respawning after hazards or falls.
    /// Also supports snapping to a named spawn point (e.g. JungleStart, Lighthouse_StartPoint) on scene start.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerRespawn : MonoBehaviour
    {
        [Header("Spawn & Safety")]
        [Tooltip("Optional fallback spawn point GameObject name in this scene (e.g. JungleStart or Lighthouse_StartPoint)")]
        [SerializeField] private string defaultSpawnPointName = "";
        [SerializeField] private bool allowHazardDeath = true;
        [Tooltip("If true, touching a hazard or falling restarts the entire current scene instead of teleporting to checkpoint")]
        [SerializeField] private bool restartSceneOnDeath = false;
        [SerializeField] private float fallThresholdY = -15f;
        [SerializeField] private float respawnCooldown = 0.35f;
        [SerializeField] private LayerMask hazardLayers = ~0;

        [Header("Debug UI")]
        [SerializeField] private bool showDebugRespawnBanner = true;

        public static event Action OnAnyPlayerRespawned;
        public static event Action OnAnyRespawnBannerRequested;

        public event Action<Vector3> OnCheckpointUpdated;
        public event Action OnPlayerRespawned;
        public event Action OnWaterDeathRequested;

        public bool RestartsSceneOnDeath => restartSceneOnDeath;

        public void SetDebugBannerEnabled(bool enabled)
        {
            showDebugRespawnBanner = enabled;
        }

        private CharacterController controller;
        private PlayerController playerController;
        private Vector3 checkpointPosition;
        private Quaternion checkpointRotation;
        private float lastRespawnTime = -10f;
        private float respawnBannerTimer;
        private bool awaitingWaterRetry;
        private GUIStyle bannerStyle;
        private readonly Collider[] overlapBuffer = new Collider[16];

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            playerController = GetComponent<PlayerController>();
        }

        private void Start()
        {
            string spawnName = GameSaveSystem.ConsumePendingSpawnPoint();
            if (string.IsNullOrWhiteSpace(spawnName))
            {
                spawnName = defaultSpawnPointName;
            }

            if (!string.IsNullOrWhiteSpace(spawnName))
            {
                GameObject spawnObj = GameObject.Find(spawnName.Trim());
                if (spawnObj != null)
                {
                    Quaternion uprightRot = Quaternion.Euler(0f, spawnObj.transform.eulerAngles.y, 0f);
                    controller.enabled = false;
                    transform.SetPositionAndRotation(spawnObj.transform.position, uprightRot);
                    Physics.SyncTransforms();
                    controller.enabled = true;
                }
            }

            checkpointPosition = transform.position;
            checkpointRotation = transform.rotation;
        }

        private void Update()
        {
            if (respawnBannerTimer > 0f)
            {
                respawnBannerTimer -= Time.deltaTime;
            }

            if (awaitingWaterRetry || Time.timeScale <= 0f || Time.time - lastRespawnTime < respawnCooldown)
            {
                return;
            }

            if (transform.position.y < fallThresholdY)
            {
                Respawn(showBanner: allowHazardDeath);
                return;
            }

            if (allowHazardDeath && TryGetTouchingHazard(out var hazard))
            {
                RespawnFromHazard(hazard);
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
            Respawn(showBanner: allowHazardDeath);
        }

        public void RespawnFromHazard(HazardZone hazard)
        {
            RequestRespawn(showBanner: allowHazardDeath, fromWater: hazard && hazard.IsWater);
        }

        public void RetryWaterDeath()
        {
            if (!awaitingWaterRetry) return;
            awaitingWaterRetry = false;
            PerformRespawn(showBanner: false);
        }

        private void Respawn(bool showBanner) => RequestRespawn(showBanner, fromWater: false);

        private void RequestRespawn(bool showBanner, bool fromWater)
        {
            if (awaitingWaterRetry || Time.timeScale <= 0f || Time.time - lastRespawnTime < respawnCooldown)
            {
                return;
            }

            if (fromWater && OnWaterDeathRequested != null)
            {
                awaitingWaterRetry = true;
                OnWaterDeathRequested.Invoke();
                return;
            }

            PerformRespawn(showBanner);
        }

        private void PerformRespawn(bool showBanner)
        {
            lastRespawnTime = Time.time;

            if (restartSceneOnDeath)
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                );
                return;
            }

            controller.enabled = false;
            transform.SetPositionAndRotation(checkpointPosition, checkpointRotation);
            Physics.SyncTransforms();
            controller.enabled = true;

            if (playerController != null)
            {
                playerController.ResetVelocity();
            }

            if (showBanner)
            {
                if (OnAnyRespawnBannerRequested != null)
                {
                    OnAnyRespawnBannerRequested.Invoke();
                }
                else
                {
                    respawnBannerTimer = 1.5f;
                }
            }

            Debug.Log($"[Respawn] Player returned to {checkpointPosition}");
            OnPlayerRespawned?.Invoke();
            OnAnyPlayerRespawned?.Invoke();
        }

        private bool TryGetTouchingHazard(out HazardZone hazard)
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

                hazard = col.GetComponentInParent<HazardZone>();
                if (hazard || col.CompareTag("Hazard"))
                {
                    return true;
                }
            }

            hazard = null;
            return false;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!allowHazardDeath)
            {
                return;
            }

            var hazard = hit.collider.GetComponentInParent<HazardZone>();
            if (hazard || hit.collider.CompareTag("Hazard"))
            {
                RespawnFromHazard(hazard);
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
