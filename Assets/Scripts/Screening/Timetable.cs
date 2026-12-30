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

        /// <summary>회차를 넣거나 뺐을 때.</summary>
        public event System.Action Changed;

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

        /// <summary>이 회차가 끝난 뒤 청소를 마쳐야 하는 시각. 같은 관의 다음 상영 시작, 없으면 영업 종료다.</summary>
        public int CleanUntil(ScreeningSchedule.Show show)
        {
            int until = closeMinute;
            foreach (var other in shows)
                if (other.room == show.room && other.startMinute > show.startMinute && other.startMinute < until) until = other.startMinute;
            return until;
        }

        public bool TryAdd(ScreeningSchedule.Show show)
        {
            if (!CanPlace(show)) return false;
            shows.Add(show);
            Changed?.Invoke();
            return true;
        }

        /// <summary>표를 통째로 바꾼다(불러오기). 지금 규칙에 맞지 않는 회차는 뺀다.</summary>
        public void Replace(IEnumerable<ScreeningSchedule.Show> next)
        {
            shows.Clear();
            foreach (var show in next)
                if (CanPlace(show)) shows.Add(show);
            Changed?.Invoke();
        }

        public bool Remove(ScreeningSchedule.Show show)
        {
            if (!shows.Remove(show)) return false;
            Changed?.Invoke();
            return true;
        }
    }
}
