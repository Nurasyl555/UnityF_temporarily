using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Two-colour vertex gradient for any uGUI Graphic (Image, RawImage...).
    /// The gradient spans the Graphic's own rect and is multiplied with the vertex colour,
    /// so set the Image colour to white to get the exact gradient colours.
    /// </summary>
    [AddComponentMenu("UI/Effects/Sunfall Gradient")]
    [DisallowMultipleComponent]
    public class UIGradient : BaseMeshEffect
    {
        public enum Direction { Horizontal, Vertical }

        [SerializeField] private Direction direction = Direction.Vertical;
        [Tooltip("Left (horizontal) or bottom (vertical) colour.")]
        [SerializeField] private Color startColor = Color.white;
        [Tooltip("Right (horizontal) or top (vertical) colour.")]
        [SerializeField] private Color endColor = Color.white;

        public void Configure(Direction newDirection, Color start, Color end)
        {
            direction = newDirection;
            startColor = start;
            endColor = end;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            Rect rect = graphic.rectTransform.rect;
            bool horizontal = direction == Direction.Horizontal;
            float min = horizontal ? rect.xMin : rect.yMin;
            float size = horizontal ? rect.width : rect.height;
            if (size <= 0.0001f) return;

            UIVertex vertex = default;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                float position = horizontal ? vertex.position.x : vertex.position.y;
                float t = Mathf.Clamp01((position - min) / size);
                vertex.color = (Color32)((Color)vertex.color * Color.Lerp(startColor, endColor, t));
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
