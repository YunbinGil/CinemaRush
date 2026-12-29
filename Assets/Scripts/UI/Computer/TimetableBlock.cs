using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>시간표의 영화 카드나 회차 블록 하나. 끌기만 알리고 처리는 <see cref="TimetablePanel"/>이 한다.</summary>
    public class TimetableBlock : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text label;
        [Tooltip("블록 뒤의 청소 간격 빗금. 영화 카드에는 없다")]
        [SerializeField] private RectTransform cleanup;
        [SerializeField] private CanvasGroup group;

        public event Action<TimetableBlock, PointerEventData> DragStarted;
        public event Action<PointerEventData> Dragged;
        public event Action<PointerEventData> DragEnded;

        public RectTransform Rect => (RectTransform)transform;

        public void Show(string text, Color color)
        {
            gameObject.SetActive(true);
            label.text = text;
            background.color = color;
            SetDimmed(false);
        }

        /// <summary>왼쪽 위를 기준으로 놓는다.</summary>
        public void Place(float x, float width, float cleanupWidth)
        {
            Rect.anchoredPosition = new Vector2(x, Rect.anchoredPosition.y);
            Rect.sizeDelta = new Vector2(width, Rect.sizeDelta.y);
            if (cleanup != null) cleanup.sizeDelta = new Vector2(cleanupWidth, cleanup.sizeDelta.y);
        }

        public void SetDimmed(bool dimmed) => group.alpha = dimmed ? 0.35f : 1f;

        public void Hide() => gameObject.SetActive(false);

        public void OnBeginDrag(PointerEventData eventData) => DragStarted?.Invoke(this, eventData);

        public void OnDrag(PointerEventData eventData) => Dragged?.Invoke(eventData);

        public void OnEndDrag(PointerEventData eventData) => DragEnded?.Invoke(eventData);
    }
}
