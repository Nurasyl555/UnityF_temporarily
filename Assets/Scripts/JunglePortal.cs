using SunfallHaven.Interaction;
using UnityEngine;

namespace SunfallHaven.Core
{
    /// <summary>
    /// Jungle portal to Lighthouse. Blocks passage until the required cuttable trees are cleared.
    /// </summary>
    public class JunglePortal : ScenePortal
    {
        [Header("Jungle Objective Requirement")]
        [Tooltip("0 = must cut ALL CuttableTree objects marked as Counts Toward Portal Goal. Or set a specific number (e.g. 3).")]
        [SerializeField] private int requiredCutTreesCount = 0;

        [SerializeField] private string incompleteTreesMessage = "Cut the path trees first!";

        public void GetProgress(out int cutCount, out int targetCount)
        {
            CuttableTree.GetGoalProgress(out cutCount, out int totalCount);
            targetCount = requiredCutTreesCount > 0 ? Mathf.Min(requiredCutTreesCount, totalCount) : totalCount;
        }

        protected override bool IsUnlocked(GameObject player)
        {
            GetProgress(out int cutCount, out int targetCount);
            return cutCount >= targetCount;
        }

        protected override string GetBlockedMessage()
        {
            GetProgress(out int cutCount, out int targetCount);
            return $"{incompleteTreesMessage} ({cutCount}/{targetCount})";
        }
    }
}
