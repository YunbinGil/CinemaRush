using System;
using System.Collections;
using CinemaRush.Screening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary><see cref="TicketCounterUI"/>의 표 한 장. 마우스를 올리면 살짝 들린다.</summary>
    public class TicketSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button button;
        [Tooltip("들리는 부분. 이 오브젝트는 레이아웃이 자리를 정한다")]
        [SerializeField] private RectTransform paper;
        [SerializeField] private TMP_Text roomText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private RectTransform stamp;
        [SerializeField, Min(0f)] private float lift = 18f;

        private int shownRoom;
        private int shownMinute;

        public event Action<TicketSlot> Picked;

        public ScreeningSession Session { get; private set; }

        private void Awake() => button.onClick.AddListener(() => Picked?.Invoke(this));

        public void Show(ScreeningSession session, int room, int minute)
        {
            if (gameObject.activeSelf && session == Session && room == shownRoom && minute == shownMinute) return;

            Session = session;
            shownRoom = room;
            shownMinute = minute;
            roomText.SetText("{0}관", room);
            timeText.SetText("{0:00}:{1:00}", minute / 60, minute % 60);
            titleText.text = session.Movie.Title;
            stamp.gameObject.SetActive(false);
            paper.anchoredPosition = Vector2.zero;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            Session = null;
            gameObject.SetActive(false);
        }

        /// <summary>발권 도장을 크게 내려 찍는다.</summary>
        public IEnumerator Stamp(float seconds)
        {
            stamp.gameObject.SetActive(true);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                stamp.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, t / seconds);
                yield return null;
            }
            stamp.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData) => paper.anchoredPosition = Vector2.up * lift;

        public void OnPointerExit(PointerEventData eventData) => paper.anchoredPosition = Vector2.zero;
    }
}
