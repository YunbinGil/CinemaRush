using CinemaRush.Screening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>오늘의 상영표 한 줄.</summary>
    public class ScheduleRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private TMP_Text movieText;
        [Tooltip("지금 할 줄에만 켜는 형광펜 칠")]
        [SerializeField] private Image highlight;
        [SerializeField] private CanvasGroup group;
        [Tooltip("지난 줄의 투명도")]
        [SerializeField, Range(0f, 1f)] private float pastAlpha = 0.4f;

        public void Show(in StaffTask task)
        {
            group.alpha = 1f;
            timeText.text = $"{task.Start / 60:00}:{task.Start % 60:00}";
            actionText.text = $"{task.RoomNumber}관 {Name(task.Action)}";
            movieText.text = task.Movie.Title;
        }

        public void SetTime(in StaffTask task, int minute)
        {
            highlight.enabled = minute >= task.Start && minute < task.End;
            group.alpha = minute >= task.End ? pastAlpha : 1f;
        }

        public void Clear() => group.alpha = 0f;

        private static string Name(StaffAction action) => action switch
        {
            StaffAction.Entrance => "입장",
            StaffAction.Check => "확인",
            _ => "퇴장",
        };
    }
}
