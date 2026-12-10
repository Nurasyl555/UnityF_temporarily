using System.Collections.Generic;
using UnityEngine;

namespace SunfallHaven.Interaction
{
    // Existing small white trees in Jungle_Work already have this component.
    public class TrapWhiteTree : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float shelterRadius = 10f;
        [SerializeField, Min(0f)] private float heightTolerance = 6f;
        private static readonly List<TrapWhiteTree> activeTrees = new List<TrapWhiteTree>();

        private void OnEnable() => activeTrees.Add(this);
        private void OnDisable() => activeTrees.Remove(this);

        public static bool Shelters(Transform player)
        {
            foreach (var tree in activeTrees)
            {
                if (!tree || tree.gameObject.scene != player.gameObject.scene) continue;
                Vector3 offset = player.position - tree.transform.position;
                if (Mathf.Abs(offset.y) <= tree.heightTolerance &&
                    offset.x * offset.x + offset.z * offset.z <= tree.shelterRadius * tree.shelterRadius)
                    return true;
            }
            return false;
        }
    }
}
