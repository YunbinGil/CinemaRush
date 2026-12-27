using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 편성 규칙과 처음 시간표. 플레이어가 바꾸는 시간표(#29)는 <c>Screening.Timetable</c>이 들고 있고,
    /// 여기 값은 그 시작 상태다.
    /// </summary>
    [CreateAssetMenu(fileName = "ScreeningSchedule", menuName = "CinemaRush/Screening Schedule")]
    public class ScreeningSchedule : ScriptableObject
    {
        [Serializable]
        public struct Show
        {
            [Tooltip("관 번호. 0이 1관")]
            [Min(0)] public int room;
            public MovieData movie;
            [Tooltip("상영 시작 시각(자정부터 게임 분). 600이면 10:00")]
            [Range(0, 1439)] public int startMinute;

            public int EndMinute => startMinute + movie.RunMinutes;
        }

        [SerializeField] private Show[] defaultShows;
        [Tooltip("같은 관에서 앞 상영이 끝나고 다음 상영을 시작하기까지 최소 게임 분")]
        [SerializeField, Min(0)] private int minIntervalMinutes = 30;

        public Show[] DefaultShows => defaultShows;
        public int MinIntervalMinutes => minIntervalMinutes;
    }
}
