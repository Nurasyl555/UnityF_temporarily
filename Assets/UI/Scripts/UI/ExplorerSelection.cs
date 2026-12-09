using System;
using SunfallHaven.Core;
using SunfallHaven.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    public sealed class ExplorerSelection : MonoBehaviour
    {
        private static ExplorerSelection current;
        private Action start;
        private GameObject returnFocus;
        private ExplorerOptions options;
        private static readonly Color Cream = new Color32(255, 241, 211, 255);

        public static void Open(Action beginGame, GameObject backFocus = null)
        {
            if (current || SceneLoader.IsLoading) return;
            var root = new GameObject("Choose Explorer", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            current = root.AddComponent<ExplorerSelection>();
            current.start = beginGame;
            current.returnFocus = backFocus ? backFocus : EventSystem.current?.currentSelectedGameObject;
            current.Build();
        }

        private void Build()
        {
            options = ExplorerOptions.Load();
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue - 1;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 600);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var backdrop = Rect("Island", transform, Vector2.zero, Vector2.zero);
            var artwork = Resources.Load<SunfallArtwork>("SunfallArtwork");
            var photo = artwork ? artwork.Get("Island") : null;
            if (!photo) photo = Resources.Load<Texture2D>("SunfallUI/Island");
            if (photo)
            {
                var raw = backdrop.gameObject.AddComponent<RawImage>();
                raw.texture = photo;
                var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = (float)photo.width / photo.height;
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }
            var shade = Rect("Shade", transform, Vector2.zero, Vector2.zero);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            shade.gameObject.AddComponent<Image>().color = new Color32(8, 16, 20, photo ? (byte)125 : (byte)255);

            Label(transform, "Choose your explorer", 38, new Vector2(0, 214), new Vector2(840, 64), heading: true);
            var woman = Card("Woman", true, -133, options.womanPortrait);
            var man = Card("Man", false, 133, options.manPortrait);
            var backBox = Rect("Back", transform, new Vector2(0, -223), new Vector2(124, 44));
            var back = PanelButton(backBox, isBack: true);
            Label(backBox, "Back", 20, Vector2.zero, backBox.sizeDelta);
            back.onClick.AddListener(Cancel);

            Link(woman, man, man, back, back);
            Link(man, woman, woman, back, back);
            Link(back, woman, man, woman, man);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(woman.gameObject);
        }

        private Button Card(string title, bool isWoman, float x, Sprite portrait)
        {
            var card = Rect(title, transform, new Vector2(x, 0), new Vector2(242, 344));
            var button = PanelButton(card);
            var art = Rect("Portrait", card, new Vector2(0, 21), new Vector2(210, 280));
            var image = art.gameObject.AddComponent<Image>();
            image.sprite = portrait;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Label(card, title, 25, new Vector2(0, -139), new Vector2(215, 44));
            button.onClick.AddListener(() => Choose(isWoman));
            return button;
        }

        private Button PanelButton(RectTransform rect, bool isBack = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = options.roundedPanel;
            image.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<ExplorerButton>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = isBack ? new Color32(179, 47, 41, 255) : new Color32(12, 17, 20, 134);
            colors.selectedColor = isBack ? new Color32(199, 60, 46, 255) : new Color32(59, 40, 42, 166);
            colors.highlightedColor = isBack ? new Color32(226, 68, 52, 255) : new Color32(164, 48, 40, 205);
            colors.pressedColor = new Color32(126, 35, 33, 241);
            button.colors = colors;
            return button;
        }

        private static void Link(Button item, Button left, Button right, Button up, Button down)
        {
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left,
                selectOnRight = right, selectOnUp = up, selectOnDown = down };
        }

        private static RectTransform Rect(string title, Transform parent, Vector2 pos, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return rect;
        }

        private void Label(Transform parent, string value, float size, Vector2 pos, Vector2 bounds, bool heading = false)
        {
            var text = Rect(value, parent, pos, bounds).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = heading ? options.headingFont : options.buttonFont;
            text.fontSharedMaterial = heading ? options.headingMaterial : options.buttonMaterial;
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Cream;
            text.fontStyle = FontStyles.Bold;
            text.fontSize = size;
            text.raycastTarget = false;
        }

        private void Update()
        {
            if (UIInput.CancelPressedThisFrame()) Cancel();
        }

        private void Choose(bool woman)
        {
            if (start == null) return;
            var beginGame = start;
            start = null;
            ExplorerOptions.SaveChoice(woman);
            Destroy(gameObject);
            beginGame();
        }

        private void Cancel()
        {
            if (start == null) return;
            start = null;
            if (returnFocus && EventSystem.current) EventSystem.current.SetSelectedGameObject(returnFocus);
            Destroy(gameObject);
        }
    }
}
