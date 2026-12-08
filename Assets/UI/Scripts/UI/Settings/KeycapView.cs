using SunfallHaven.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    /// <summary>
    /// Chunky 3D keycap for the Controls tab. The face sits on a darker "side" layer and
    /// physically sinks + lights up while the real key is held, so players can try the
    /// bindings right in the menu.
    /// </summary>
    [DisallowMultipleComponent]
    public class KeycapView : MonoBehaviour
    {
        [SerializeField] private GameKey key;
        [SerializeField] private RectTransform face;
        [SerializeField] private Graphic faceGraphic;
        [SerializeField] private Graphic glow;
        [SerializeField] private TMP_Text label;
        [SerializeField] private float depth = 7f;
        [SerializeField] private Color faceIdle = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
        [SerializeField] private Color facePressed = new Color32(0xFF, 0xD1, 0x66, 0xFF);
        [SerializeField] private Color labelIdle = new Color32(0x22, 0x10, 0x2E, 0xFF);
        [SerializeField] private Color labelPressed = new Color32(0xE0, 0x53, 0x3D, 0xFF);
        [SerializeField, Min(1f)] private float sharpness = 28f;

        private float amount;
        private float flash;
        private bool wasHeld;

        public GameKey Key => key;

        private void OnDisable()
        {
            amount = flash = 0f;
            wasHeld = false;
            Apply();
        }

        private void Update()
        {
            bool held = GameInput.IsHeld(key);
            if (held && !wasHeld) flash = 1f;
            wasHeld = held;

            float dt = Time.unscaledDeltaTime;
            amount = Mathf.Lerp(amount, held ? 1f : 0f, UITween.Damp(sharpness, dt));
            flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
            Apply();
        }

        private void Apply()
        {
            if (face != null) face.anchoredPosition = new Vector2(0f, depth * 0.5f - depth * amount);
            if (faceGraphic != null) faceGraphic.color = Color.Lerp(faceIdle, facePressed, amount);
            if (label != null) label.color = Color.Lerp(labelIdle, labelPressed, amount);
            if (glow != null)
            {
                Color c = glow.color;
                c.a = Mathf.Clamp01(amount * 0.55f + flash * 0.45f);
                glow.color = c;
                glow.rectTransform.localScale = Vector3.one * (1f + flash * 0.25f);
            }
        }
    }
}
