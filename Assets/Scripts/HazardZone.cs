using UnityEngine;

namespace SunfallHaven.Respawn
{
    /// <summary>
    /// Trigger hazard (e.g. deep water or spikes) that instantly respawns the Player at the last checkpoint.
    /// </summary>
    public class HazardZone : MonoBehaviour
    {
        private float lastRespawnTime = -1f;

        private void OnTriggerEnter(Collider other)
        {
            TryRespawn(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryRespawn(other);
        }

        private void TryRespawn(Collider other)
        {
            if (Time.time - lastRespawnTime < 0.25f)
            {
                return;
            }

            if (!other.CompareTag("Player"))
            {
                return;
            }

            PlayerRespawn respawn = other.GetComponent<PlayerRespawn>();
            if (respawn != null)
            {
                lastRespawnTime = Time.time;
                respawn.Respawn();
            }
        }
    }
}
