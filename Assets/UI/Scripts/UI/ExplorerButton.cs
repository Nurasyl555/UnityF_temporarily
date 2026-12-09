using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfallHaven.UI
{
    public sealed class ExplorerButton : Button
    {
        private bool pointerInside;

        public override void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            base.OnPointerEnter(eventData);
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            base.OnPointerExit(eventData);
        }

        protected override void OnDisable()
        {
            pointerInside = false;
            base.OnDisable();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            // A card can keep keyboard focus while the pointer enters and leaves it.
            if (state == SelectionState.Selected && pointerInside)
                state = SelectionState.Highlighted;

            base.DoStateTransition(state, instant);
        }
    }
}
