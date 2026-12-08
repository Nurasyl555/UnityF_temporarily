using UnityEngine;

namespace SunfallHaven.Respawn
{
    /// <summary>
    /// Trigger hazard (e.g. deep water or spikes) that sends the player through the level's respawn flow.
    /// </summary>
    public class HazardZone : MonoBehaviour
    {
        [SerializeField] private bool isWater;

        private Collider hazardCollider;
        private float lastRespawnTime = -1f;

        public bool IsWater => isWater;

        private void Awake()
        {
            hazardCollider = GetComponent<Collider>();
        }

        public bool IsNearWater(Vector3 position, float distance)
        {
            if (!IsWater || !isActiveAndEnabled || !hazardCollider || !hazardCollider.enabled) return false;
            Vector3 offset = hazardCollider.ClosestPoint(position) - position;
            return offset.sqrMagnitude <= distance * distance;
        }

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
                respawn.RespawnFromHazard(this);
            }
        }
    }
}
