using System.Collections;
using System.Collections.Generic;
using SunfallHaven.Inventory;
using SunfallHaven.Respawn;
using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Cuttable jungle tree. Shows "Press E to cut", requires Machete,
    /// falls/disappears to clear the path, and restores if the player dies in Jungle.
    /// </summary>
    public class CuttableTree : MonoBehaviour, IInteractable
    {
        [Header("Cutting Settings")]
        [SerializeField] private string requiredItemId = "Machete";
        [SerializeField] private string cutPrompt = "Press E to cut";
        [SerializeField] private string missingItemPrompt = "Need Machete to cut";
        [SerializeField] private bool countsTowardPortalGoal = true;
        [Tooltip("Group tag for objectives (e.g. Default for Jungle, Island1 for palms, Island2 for pines)")]
        [SerializeField] private string treeGroup = "Default";

        [Header("Fall Effect")]
        [SerializeField] private bool fallBeforeHide = true;
        [SerializeField] private float fallDuration = 0.35f;

        private static readonly List<CuttableTree> AllTrees = new List<CuttableTree>();

        private Collider[] colliders;
        private Renderer[] renderers;
        private Vector3 initialLocalPos;
        private Quaternion initialLocalRot;
        private Coroutine fallRoutine;
        private bool isCut;

        public bool IsCut => isCut;
        public bool CountsTowardGoal => countsTowardPortalGoal;
        public string TreeGroup => string.IsNullOrWhiteSpace(treeGroup) ? "Default" : treeGroup.Trim();

        private void Awake()
        {
            if (GetComponentInChildren<Collider>(true) == null)
            {
                CapsuleCollider fallback = gameObject.AddComponent<CapsuleCollider>();
                fallback.center = new Vector3(0f, 1.8f, 0f);
                fallback.radius = 0.9f;
                fallback.height = 4f;
            }

            colliders = GetComponentsInChildren<Collider>(true);
            renderers = GetComponentsInChildren<Renderer>(true);
            initialLocalPos = transform.localPosition;
            initialLocalRot = transform.localRotation;
        }

        private void OnEnable()
        {
            if (!AllTrees.Contains(this))
            {
                AllTrees.Add(this);
            }

            PlayerRespawn.OnAnyPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            AllTrees.Remove(this);
            PlayerRespawn.OnAnyPlayerRespawned -= HandlePlayerRespawned;
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            if (isCut)
            {
                return string.Empty;
            }

            return HasMachete(interactor) ? cutPrompt : missingItemPrompt;
        }

        public bool CanInteract(GameObject interactor)
        {
            return !isCut && HasMachete(interactor);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            isCut = true;
            SetCollidersEnabled(false);

            if (fallBeforeHide && gameObject.activeInHierarchy)
            {
                fallRoutine = StartCoroutine(FallAndHideRoutine());
            }
            else
            {
                SetRenderersEnabled(false);
            }

            Debug.Log($"[Jungle] Cut tree: {gameObject.name}");
        }

        public static void GetGoalProgress(out int cutCount, out int totalCount)
        {
            GetGroupProgress("Default", out cutCount, out totalCount);
        }

        public static void GetGroupProgress(string groupName, out int cutCount, out int totalCount)
        {
            cutCount = 0;
            totalCount = 0;
            string targetGroup = string.IsNullOrWhiteSpace(groupName) ? "Default" : groupName.Trim();

            for (int i = 0; i < AllTrees.Count; i++)
            {
                CuttableTree tree = AllTrees[i];
                if (tree != null && tree.countsTowardPortalGoal &&
                    string.Equals(tree.TreeGroup, targetGroup, System.StringComparison.OrdinalIgnoreCase))
                {
                    totalCount++;
                    if (tree.isCut)
                    {
                        cutCount++;
                    }
                }
            }
        }

        public void RestoreTree()
        {
            if (fallRoutine != null)
            {
                StopCoroutine(fallRoutine);
                fallRoutine = null;
            }

            isCut = false;
            transform.localPosition = initialLocalPos;
            transform.localRotation = initialLocalRot;
            SetCollidersEnabled(true);
            SetRenderersEnabled(true);
        }

        private void HandlePlayerRespawned()
        {
            RestoreTree();
        }

        private IEnumerator FallAndHideRoutine()
        {
            Quaternion startRot = initialLocalRot;
            Quaternion targetRot = initialLocalRot * Quaternion.Euler(85f, 0f, 0f);
            float elapsed = 0f;

            while (elapsed < fallDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, fallDuration));
                transform.localRotation = Quaternion.Slerp(startRot, targetRot, t * t);
                yield return null;
            }

            SetRenderersEnabled(false);
            fallRoutine = null;
        }

        private bool HasMachete(GameObject interactor)
        {
            if (string.IsNullOrWhiteSpace(requiredItemId))
            {
                return true;
            }

            PlayerInventory inventory = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            return inventory != null && inventory.HasItem(requiredItemId);
        }

        private void SetCollidersEnabled(bool enabledState)
        {
            if (colliders == null) return;
            foreach (Collider col in colliders)
            {
                if (col != null) col.enabled = enabledState;
            }
        }

        private void SetRenderersEnabled(bool enabledState)
        {
            if (renderers == null) return;
            foreach (Renderer rend in renderers)
            {
                if (rend != null) rend.enabled = enabledState;
            }
        }
    }
}
