using CinemaRush.Core;

namespace CinemaRush.Screening
{
    public enum IncidentState
    {
        /// <summary>일어났고 해결해야 한다.</summary>
        Open,
        Resolved,
        /// <summary>제한 시간을 넘기거나 상영이 끝날 때까지 해결하지 못했다.</summary>
        Missed,
    }

    /// <summary>상영 중에 일어난 돌발 이벤트 한 건. 상태는 <see cref="IncidentManager"/>만 바꾼다.</summary>
    public class Incident
    {
        public Incident(IncidentType type, ScreeningSession session, int roomNumber, float limit)
        {
            Type = type;
            Session = session;
            RoomNumber = roomNumber;
            Limit = limit;
            Deadline = session.Clock + limit;
        }

        public IncidentType Type { get; }
        public ScreeningSession Session { get; }
        /// <summary>1부터 센 관 번호.</summary>
        public int RoomNumber { get; }
        /// <summary>해결해야 하는 시간(게임 분).</summary>
        public float Limit { get; }
        /// <summary>이때까지 해결해야 한다. 상영 시작 기준 게임 분.</summary>
        public float Deadline { get; }
        public IncidentState State { get; internal set; }
    }
}
