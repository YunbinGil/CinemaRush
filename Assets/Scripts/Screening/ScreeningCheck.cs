using CinemaRush.Data;

namespace CinemaRush.Screening
{
    public enum CheckState
    {
        /// <summary>아직 요청 전.</summary>
        Waiting,
        /// <summary>요청이 왔고 확인해야 한다.</summary>
        Requested,
        /// <summary>관에 들어가 봤고 무전 보고가 남았다.</summary>
        Observed,
        /// <summary>보고까지 마쳤다.</summary>
        Done,
        /// <summary>제한 시간을 넘겼다.</summary>
        Missed,
    }

    /// <summary>회차 하나의 점검. 상태는 <see cref="ScreeningCheckManager"/>만 바꾼다.</summary>
    public class ScreeningCheck
    {
        public ScreeningCheck(ScreeningSession session, int roomNumber)
        {
            Session = session;
            RoomNumber = roomNumber;
        }

        public ScreeningSession Session { get; }
        /// <summary>1부터 센 관 번호.</summary>
        public int RoomNumber { get; }
        public CheckState State { get; internal set; }
        /// <summary>이 회차에 실제로 생긴 이상. 먼저 고쳐도 보고의 정답은 바뀌지 않는다.</summary>
        public CheckKind Anomalies { get; internal set; }
        /// <summary>맞게 보고해 이제 고쳐야 하는 것.</summary>
        public CheckKind PendingFix { get; internal set; }
        /// <summary>보고한 때의 회차 시계(게임 분).</summary>
        public float ReportedAt { get; internal set; }
        public bool IsOpen => State == CheckState.Requested || State == CheckState.Observed;
    }
}
