using CinemaRush.Data;

namespace CinemaRush.Screening
{
    public enum CheckState
    {
        /// <summary>아직 요청 전.</summary>
        Waiting,
        /// <summary>요청이 왔고 확인해야 한다.</summary>
        Requested,
        /// <summary>확인했고 무전 보고가 남았다.</summary>
        Observed,
        /// <summary>보고까지 마쳤다.</summary>
        Done,
        /// <summary>제한 시간을 넘겼다.</summary>
        Missed,
    }

    /// <summary>회차 하나의 점검 한 가지. 상태는 <see cref="ScreeningCheckManager"/>만 바꾼다.</summary>
    public class ScreeningCheck
    {
        public ScreeningCheck(ScreeningSession session, int roomNumber, ScreeningCheckSettings.Item item)
        {
            Session = session;
            RoomNumber = roomNumber;
            Kind = item.kind;
            Label = item.label;
        }

        public ScreeningSession Session { get; }
        /// <summary>1부터 센 관 번호.</summary>
        public int RoomNumber { get; }
        public CheckKind Kind { get; }
        /// <summary>안내 문구에 쓰는 이름. 예: 온도.</summary>
        public string Label { get; }
        public CheckState State { get; internal set; }
        /// <summary>확인한 내용을 그대로 읽을 수 있는 글. 예: 22.6°C. <see cref="CheckState.Observed"/>부터 쓴다.</summary>
        public string Result { get; internal set; }
        public bool IsOpen => State == CheckState.Requested || State == CheckState.Observed;
    }
}
