namespace CinemaRush.Screening
{
    public enum CheckState
    {
        /// <summary>아직 요청 전.</summary>
        Waiting,
        /// <summary>요청이 왔고 온도를 재야 한다.</summary>
        Requested,
        /// <summary>온도를 쟀고 무전 보고가 남았다.</summary>
        Measured,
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
        /// <summary>마지막으로 잰 온도(℃). <see cref="CheckState.Measured"/>부터 쓴다.</summary>
        public float Temperature { get; internal set; }
        public bool IsOpen => State == CheckState.Requested || State == CheckState.Measured;
    }
}
