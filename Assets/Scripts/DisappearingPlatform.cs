using System.Collections;
using System.Collections.Generic;
using SunfallHaven.Respawn;
using UnityEngine;

namespace SunfallHaven.Environment
{
    /// <summary>
    /// Platform (e.g. black crate on Beach) that disappears ~2 seconds after the player lands on it,
    /// and automatically restores when the player dies and respawns.
    /// </summary>
    public class DisappearingPlatform : MonoBehaviour
    {
        [Header("Timing")]
        [Tooltip("Delay in seconds after player lands before the box disappears")]
        [SerializeField] private float disappearDelay = 2f;

        [Tooltip("Optional automatic restore time (0 = restore only when player respawns)")]
        [SerializeField] private float autoRestoreDelay = 0f;

        [Header("Visual Feedback")]
        [Tooltip("Optional shake intensity during the last 0.6s before disappearing")]
        [SerializeField] private float shakeIntensity = 0.04f;

        private static readonly List<DisappearingPlatform> AllPlatforms = new List<DisappearingPlatform>();

        private Collider[] colliders;
        private Renderer[] renderers;
        private Vector3 initialLocalPosition;
        private Coroutine activeRoutine;
        private bool isTriggered;
        private bool isHidden;

        private void Awake()
        {
            colliders = GetComponentsInChildren<Collider>(true);
            renderers = GetComponentsInChildren<Renderer>(true);
            initialLocalPosition = transform.localPosition;
        }

        private void OnEnable()
        {
            if (!AllPlatforms.Contains(this))
            {
                AllPlatforms.Add(this);
            }

            PlayerRespawn.OnAnyPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            AllPlatforms.Remove(this);
            PlayerRespawn.OnAnyPlayerRespawned -= HandlePlayerRespawned;
        }

        public void NotifyPlayerStepped()
        {
            if (isTriggered || isHidden)
            {
                return;
            }

            isTriggered = true;
            activeRoutine = StartCoroutine(DisappearSequence());
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                NotifyPlayerStepped();
            }
        }

        private IEnumerator DisappearSequence()
        {
            float elapsed = 0f;
            float warningStart = Mathf.Max(0f, disappearDelay - 0.6f);

            while (elapsed < disappearDelay)
            {
                elapsed += Time.deltaTime;

                if (elapsed >= warningStart && shakeIntensity > 0f)
                {
                    Vector3 offset = new Vector3(
                        Random.Range(-shakeIntensity, shakeIntensity),
                        0f,
                        Random.Range(-shakeIntensity, shakeIntensity)
                    );
                    transform.localPosition = initialLocalPosition + offset;
                }

                yield return null;
            }

            transform.localPosition = initialLocalPosition;
            SetPlatformVisible(false);

            if (autoRestoreDelay > 0f)
            {
                yield return new WaitForSeconds(autoRestoreDelay);
                RestorePlatform();
            }
        }

        public void RestorePlatform()
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }

            isTriggered = false;
            transform.localPosition = initialLocalPosition;
            SetPlatformVisible(true);
        }

        public static void RestoreAllPlatforms()
        {
            for (int i = 0; i < AllPlatforms.Count; i++)
            {
                if (AllPlatforms[i] != null)
                {
                    AllPlatforms[i].RestorePlatform();
                }
            }
        }

        private void HandlePlayerRespawned()
        {
            RestorePlatform();
        }

        private void SetPlatformVisible(bool visible)
        {
            isHidden = !visible;

            if (colliders != null)
            {
                foreach (Collider col in colliders)
                {
                    if (col != null) col.enabled = visible;
                }
            }

            if (renderers != null)
            {
                foreach (Renderer rend in renderers)
                {
                    if (rend != null) rend.enabled = visible;
                }
            }
        }
    }
}
