using UnityEngine;

namespace SunfallHaven.Respawn
{
    /// <summary>
    /// Trigger zone that updates the Player's respawn point when entered.
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        [Header("Checkpoint Settings")]
        [Tooltip("Optional child Transform for exact respawn spot. Leave empty to use this object's center.")]
        [SerializeField] private Transform spawnPoint;
        [Tooltip("Optional visual indicator (e.g. lit torch or green flag) enabled when activated.")]
        [SerializeField] private GameObject activatedVisual;

        private bool isActivated;

        private void Start()
        {
            if (activatedVisual != null)
            {
                activatedVisual.SetActive(isActivated);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isActivated || !other.CompareTag("Player"))
            {
                return;
            }

            PlayerRespawn respawn = other.GetComponent<PlayerRespawn>();
            if (respawn == null)
            {
                return;
            }

            Vector3 targetPos = spawnPoint != null ? spawnPoint.position : transform.position + Vector3.up * 0.5f;
            Quaternion targetRot = spawnPoint != null ? spawnPoint.rotation : other.transform.rotation;

            respawn.SetCheckpoint(targetPos, targetRot);
            isActivated = true;

            if (activatedVisual != null)
            {
                activatedVisual.SetActive(true);
            }
        }
    }
}
