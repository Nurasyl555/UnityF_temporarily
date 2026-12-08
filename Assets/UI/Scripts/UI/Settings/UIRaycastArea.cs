using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Invisible Graphic that only receives raycasts. Used to enlarge hit areas
    /// (e.g. a whole slider row) without drawing or overdrawing anything.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    [AddComponentMenu("UI/Sunfall Raycast Area")]
    public class UIRaycastArea : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
        }
    }
}
