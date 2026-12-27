using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Screening;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 시계와 오늘의 상영표. 창으로 몇 줄만 보이고, 맨 윗줄의 일이 지나면 종이가 한 줄 올라가 다음 줄이 나온다.
    /// 줄은 보이는 수보다 하나 더 두고, 올라간 뒤 내용을 한 칸씩 당겨 다시 쓴다.
    /// </summary>
    public class ScheduleBoardUI : MonoBehaviour
    {
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TMP_Text clockText;
        [Tooltip("위아래로 움직이는 종이")]
        [SerializeField] private RectTransform paper;
        [Tooltip("위에서부터. 마지막 줄은 올라올 때만 보인다")]
        [SerializeField] private ScheduleRowUI[] rows;
        [SerializeField, Min(1f)] private float rowHeight = 44f;
        [Tooltip("한 줄 올라가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float rollSeconds = 0.6f;
        [Tooltip("0에서 1로. 살짝 넘겼다가 돌아오게 둔다")]
        [SerializeField] private AnimationCurve rollCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private readonly List<StaffTask> tasks = new List<StaffTask>();
        private int minute = -1;
        private int top;            // 맨 윗줄에 있는 일의 순서
        private int targetTop;
        private float rollTime = -1f;   // 음수면 멈춰 있다

        private void Start()
        {
            gameManager.OnStateChanged += HandleState;
            Rebuild();
        }

        private void OnDestroy()
        {
            if (gameManager != null) gameManager.OnStateChanged -= HandleState;
        }

        private void HandleState(DayState next)
        {
            // 편성은 하루 단위로만 바뀐다. 시계가 되돌아간 뒤 그리도록 다음 Update에서 맞춘다.
            if (next == DayState.Settlement) return;
            minute = -1;
            tasks.Clear();
        }

        private void Rebuild()
        {
            StaffTimetable.Build(screening.Timetable, screening.Entry, checks.Settings, screening.CleanMinutes, tasks);
            minute = Mathf.FloorToInt(timeManager.GameMinutes);
            top = targetTop = FindTop();
            rollTime = -1f;
            paper.anchoredPosition = Vector2.zero;
            ShowRows();
            ShowTime();
        }

        private void Update()
        {
            if (minute < 0) Rebuild();

            int now = Mathf.FloorToInt(timeManager.GameMinutes);
            if (now != minute)
            {
                minute = now;
                targetTop = FindTop();
                ShowTime();
            }
            Roll();
        }

        // 아직 끝나지 않은 첫 줄. 남은 줄이 창보다 적으면 더 올리지 않는다.
        private int FindTop()
        {
            int first = 0;
            while (first < tasks.Count && tasks[first].End <= minute) first++;
            return Mathf.Clamp(first, 0, Mathf.Max(0, tasks.Count - (rows.Length - 1)));
        }

        private void Roll()
        {
            if (rollTime < 0f)
            {
                if (top >= targetTop) return;
                rollTime = 0f;
            }

            // 배속으로 여러 줄이 밀렸으면 그만큼 빨리 넘긴다.
            rollTime += Time.unscaledDeltaTime * Mathf.Max(1, targetTop - top) / rollSeconds;
            if (rollTime < 1f)
            {
                paper.anchoredPosition = new Vector2(0f, rollCurve.Evaluate(rollTime) * rowHeight);
                return;
            }

            rollTime = -1f;
            top++;
            paper.anchoredPosition = Vector2.zero;
            ShowRows();
            ShowTime();
        }

        private void ShowRows()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (top + i < tasks.Count) rows[i].Show(tasks[top + i]);
                else rows[i].Clear();
            }
        }

        private void ShowTime()
        {
            clockText.text = $"{minute / 60:00}:{minute % 60:00}";
            for (int i = 0; i < rows.Length && top + i < tasks.Count; i++) rows[i].SetTime(tasks[top + i], minute);
        }
    }
}
