using UnityEngine;
using UnityEngine.EventSystems;

namespace LatteLover.RetroMailUI
{
    public sealed class RetroMailTitleDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public RectTransform windowRect;
        private Vector2 previous;
        public void OnBeginDrag(PointerEventData e)
        {
            if (windowRect && windowRect.parent is RectTransform parent)
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out previous);
        }
        public void OnDrag(PointerEventData e)
        {
            if (!windowRect || !(windowRect.parent is RectTransform parent)) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var current);
            windowRect.anchoredPosition += current - previous;
            previous = current;
        }
    }
}
