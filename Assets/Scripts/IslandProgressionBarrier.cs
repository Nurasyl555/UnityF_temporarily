using System;
using SunfallHaven.Interaction;
using UnityEngine;

namespace SunfallHaven.Environment
{
    /// <summary>
    /// Invisible barrier blocking passage between Lighthouse islands until required tasks are completed.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class IslandProgressionBarrier : MonoBehaviour
    {
        public enum BarrierStage
        {
            Island1ToIsland2,
            Island2ToIsland3
        }

        [Header("Progression Gate")]
        [SerializeField] private BarrierStage stage = BarrierStage.Island1ToIsland2;
        [SerializeField] private string island1TreeGroup = "Island1";
        [SerializeField] private string island2TreeGroup = "Island2";
        [SerializeField] private LighthouseCampfire campfire;
        [SerializeField] private LighthouseBeacon lighthouseBeacon;

        public static event Action<string> OnAnyBarrierMessage;

        private BoxCollider barrierCollider;
        private bool isUnlocked;
        private float lastMessageTime = -10f;

        private void Awake()
        {
            barrierCollider = GetComponent<BoxCollider>();
            barrierCollider.isTrigger = false;

            if (campfire == null) campfire = FindFirstObjectByType<LighthouseCampfire>();
            if (lighthouseBeacon == null) lighthouseBeacon = FindFirstObjectByType<LighthouseBeacon>();
        }

        private void Update()
        {
            if (isUnlocked) return;

            if (AreRequirementsMet())
            {
                isUnlocked = true;
                barrierCollider.enabled = false;
                string unlockedMsg = stage == BarrierStage.Island1ToIsland2
                    ? "Island 1 cleared! Path to Island 2 is open!"
                    : "Lighthouse active! Path to Island 3 is open!";
                OnAnyBarrierMessage?.Invoke(unlockedMsg);
                Debug.Log($"[Barrier] {gameObject.name} unlocked.");
            }
        }

        public void NotifyPlayerTouched()
        {
            if (isUnlocked || Time.time - lastMessageTime < 1.5f)
            {
                return;
            }

            lastMessageTime = Time.time;
            string msg = GetBlockedMessage();
            OnAnyBarrierMessage?.Invoke(msg);
            Debug.Log($"[Barrier] Blocked: {msg}");
        }

        private bool AreRequirementsMet()
        {
            bool campfireDone = campfire == null || campfire.IsOut;
            CuttableTree.GetGroupProgress(island1TreeGroup, out int cut1, out int total1);
            bool palmsDone = total1 == 0 || cut1 >= total1;

            if (stage == BarrierStage.Island1ToIsland2)
            {
                return campfireDone && palmsDone;
            }

            CuttableTree.GetGroupProgress(island2TreeGroup, out int cut2, out int total2);
            bool pinesDone = total2 == 0 || cut2 >= total2;
            bool beaconDone = lighthouseBeacon == null || lighthouseBeacon.IsActivated;

            return campfireDone && palmsDone && pinesDone && beaconDone;
        }

        private string GetBlockedMessage()
        {
            if (campfire != null && !campfire.IsOut)
            {
                return "Put out the campfire first!";
            }

            CuttableTree.GetGroupProgress(island1TreeGroup, out int cut1, out int total1);
            if (total1 > 0 && cut1 < total1)
            {
                return $"Cut all palms on Island 1 first! ({cut1}/{total1})";
            }

            if (stage == BarrierStage.Island2ToIsland3)
            {
                CuttableTree.GetGroupProgress(island2TreeGroup, out int cut2, out int total2);
                if (total2 > 0 && cut2 < total2)
                {
                    return $"Cut all pines on Island 2 first! ({cut2}/{total2})";
                }

                if (lighthouseBeacon != null && !lighthouseBeacon.IsActivated)
                {
                    return "Activate the Lighthouse first!";
                }
            }

            return "Complete the current tasks first!";
        }
    }
}
