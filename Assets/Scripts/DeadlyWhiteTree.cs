using SunfallHaven.Respawn;
using UnityEngine;

namespace SunfallHaven.Environment
{
    /// <summary>
    /// Big deadly white pine tree in Jungle.
    /// Instantly respawns the player at JungleStart if they come closer than deathRadius.
    /// Shows a red gizmo ring in the Scene view so the designer can tune the distance easily.
    /// </summary>
    public class DeadlyWhiteTree : MonoBehaviour
    {
        [Header("Kill Radius Settings")]
        [Tooltip("Distance from the tree center where the player dies immediately")]
        [Min(0.2f)]
        [SerializeField] private float deathRadius = 2.2f;

        [Tooltip("Check horizontal (XZ) distance separately from vertical height")]
        [SerializeField] private float maxHeightDifference = 4.5f;

        [SerializeField] private Vector3 centerOffset = Vector3.zero;

        private Transform playerTransform;
        private PlayerRespawn playerRespawn;

        private void Start()
        {
            FindPlayer();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            if (playerTransform == null || playerRespawn == null)
            {
                FindPlayer();
                if (playerTransform == null || playerRespawn == null)
                {
                    return;
                }
            }

            Vector3 treeCenter = transform.position + centerOffset;
            Vector3 playerPos = playerTransform.position;

            float verticalDiff = Mathf.Abs(playerPos.y - treeCenter.y);
            if (verticalDiff > maxHeightDifference)
            {
                return;
            }

            Vector2 treeXZ = new Vector2(treeCenter.x, treeCenter.z);
            Vector2 playerXZ = new Vector2(playerPos.x, playerPos.z);

            if (Vector2.Distance(treeXZ, playerXZ) <= deathRadius &&
                !SunfallHaven.Interaction.TrapWhiteTree.Shelters(playerTransform))
            {
                playerRespawn.Respawn();
            }
        }

        private void FindPlayer()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                playerRespawn = playerObj.GetComponent<PlayerRespawn>();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.85f);
            Vector3 center = transform.position + centerOffset;
            Gizmos.DrawWireSphere(center, deathRadius);
        }
    }
}
