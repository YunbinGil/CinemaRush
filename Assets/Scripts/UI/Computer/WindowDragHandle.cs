using UnityEngine;
using UnityEngine.EventSystems;

namespace CinemaRush.UI
{
    /// <summary>창의 제목 줄. 잡고 끌면 창이 따라 움직이고, 바탕화면(창의 부모) 밖으로는 나가지 않는다.</summary>
    public class WindowDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        [SerializeField] private RectTransform window;

        private Vector2 grab;

        public void OnBeginDrag(PointerEventData eventData)
        {
            // 누른 지점을 기준으로 잡아야 끌기 시작할 때 창이 튀지 않는다.
            if (ToArea(eventData, eventData.pressPosition, out Vector2 point)) grab = (Vector2)window.localPosition - point;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!ToArea(eventData, eventData.position, out Vector2 point)) return;

            Rect area = ((RectTransform)window.parent).rect;
            Rect rect = window.rect;
            Vector2 next = point + grab;
            next.x = Mathf.Clamp(next.x, area.xMin - rect.xMin, area.xMax - rect.xMax);
            next.y = Mathf.Clamp(next.y, area.yMin - rect.yMin, area.yMax - rect.yMax);
            window.localPosition = new Vector3(next.x, next.y, window.localPosition.z);
        }

        private bool ToArea(PointerEventData eventData, Vector2 screenPoint, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)window.parent, screenPoint, eventData.pressEventCamera, out local);
    }
}
