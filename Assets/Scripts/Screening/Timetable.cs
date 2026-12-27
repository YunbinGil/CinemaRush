using System.Collections.Generic;
using CinemaRush.Data;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 하루 편성표. 매일 같은 표를 쓴다. 편성 UI(#29)는 <see cref="CanPlace"/>, <see cref="TryAdd"/>,
    /// <see cref="Remove"/>만 부르면 되고, 바꾼 내용은 다음 영업 시작부터 적용된다.
    /// </summary>
    public class Timetable
    {
        private readonly List<ScreeningSchedule.Show> shows = new List<ScreeningSchedule.Show>();
        private readonly int openMinute;
        private readonly int closeMinute;
        private readonly int minInterval;

        public Timetable(ScreeningSchedule schedule, int openMinute, int closeMinute)
        {
            this.openMinute = openMinute;
            this.closeMinute = closeMinute;
            minInterval = schedule.MinIntervalMinutes;

            foreach (var show in schedule.DefaultShows)
                if (!TryAdd(show))
                    UnityEngine.Debug.LogWarning($"편성할 수 없는 회차를 뺐습니다: {show.room + 1}관 {show.startMinute}분", schedule);
        }

        public IReadOnlyList<ScreeningSchedule.Show> Shows => shows;

        /// <summary>영업 시간 안에 끝나고, 같은 관의 다른 회차와 최소 간격을 지키는지.</summary>
        public bool CanPlace(ScreeningSchedule.Show show)
        {
            if (show.movie == null || show.startMinute < openMinute || show.EndMinute > closeMinute) return false;

            foreach (var other in shows)
            {
                if (other.room != show.room) continue;
                if (show.startMinute < other.EndMinute + minInterval && other.startMinute < show.EndMinute + minInterval) return false;
            }
            return true;
        }

        public bool TryAdd(ScreeningSchedule.Show show)
        {
            if (!CanPlace(show)) return false;
            shows.Add(show);
            return true;
        }

        public bool Remove(ScreeningSchedule.Show show) => shows.Remove(show);
    }
}
