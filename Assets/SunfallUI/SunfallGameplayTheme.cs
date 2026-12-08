using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    public sealed class SunfallGameplayTheme : ScriptableObject
    {
        public static readonly Color Cream = new Color32(255, 241, 214, 255);
        public static readonly Color Gold = new Color32(255, 209, 102, 255);
        public static readonly Color Coral = new Color32(224, 83, 61, 255);
        public static readonly Color Panel = new Color32(42, 22, 51, 232);
        public static readonly Color ButtonSecondary = new Color32(74, 49, 78, 255);

        [SerializeField] private Sprite rounded;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private Material headingShadow;

        public Image Surface(RectTransform rect, Color color, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public TMP_Text Label(RectTransform rect, string value, float size, Color color,
            TextAlignmentOptions alignment, bool heading)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = heading && headingFont ? headingFont : bodyFont;
            if (heading && headingShadow) label.fontSharedMaterial = headingShadow;
            label.text = value;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(10f, size * .68f);
            label.fontSizeMax = size;
            label.alignment = alignment;
            label.color = color;
            label.overflowMode = TextOverflowModes.Truncate;
            label.raycastTarget = false;
            return label;
        }
    }
}
