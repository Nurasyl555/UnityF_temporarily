using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Row highlight for settings rows: the background warms up, a gradient accent bar
    /// grows on the left and the label brightens while the row is hovered or while
    /// any control inside it is selected (keyboard / gamepad focus).
    /// </summary>
    [DisallowMultipleComponent]
    public class SettingsRowHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Graphic background;
        [SerializeField] private Graphic highlight;
        [SerializeField] private RectTransform accentBar;
        [SerializeField] private Graphic accentGraphic;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color labelIdle = new Color32(0xFF, 0xF1, 0xD6, 0xD9);
        [SerializeField] private Color labelActive = new Color32(0xFF, 0xD1, 0x66, 0xFF);
        [SerializeField, Range(0f, 0.4f)] private float highlightAlpha = 0.08f;
        [SerializeField] private float accentHeight = 44f;
        [SerializeField, Min(1f)] private float sharpness = 14f;

        private bool hovered;
        private float amount;

        public bool IsActiveRow
        {
            get
            {
                if (hovered) return true;
                EventSystem es = EventSystem.current;
                if (es == null || es.currentSelectedGameObject == null) return false;
                return es.currentSelectedGameObject.transform.IsChildOf(transform);
            }
        }

        private void OnDisable()
        {
            hovered = false;
            amount = 0f;
            Apply();
        }

        private void Update()
        {
            amount = Mathf.Lerp(amount, IsActiveRow ? 1f : 0f, UITween.Damp(sharpness, Time.unscaledDeltaTime));
            Apply();
        }

        private void Apply()
        {
            if (highlight != null)
            {
                Color c = highlight.color;
                c.a = highlightAlpha * amount;
                highlight.color = c;
            }

            if (accentBar != null)
            {
                accentBar.sizeDelta = new Vector2(accentBar.sizeDelta.x, Mathf.Lerp(accentHeight * 0.35f, accentHeight, amount));
            }

            if (accentGraphic != null)
            {
                Color c = accentGraphic.color;
                c.a = amount;
                accentGraphic.color = c;
            }

            if (label != null) label.color = Color.Lerp(labelIdle, labelActive, amount);
            if (background != null) background.transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData) { hovered = true; }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; }
    }
}
