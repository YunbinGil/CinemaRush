using System.Collections.Generic;
using CinemaRush.Interaction;

namespace CinemaRush.Screening
{
    /// <summary>한 회차가 끝난 뒤의 청소. 내용은 <see cref="CleaningManager"/>만 바꾼다.</summary>
    public class CleaningJob
    {
        internal readonly List<SeatMess> Messes = new List<SeatMess>();
        // 보관함에 꽂을 때까지 남은 일로 센다.
        internal readonly List<ItemPickup> Sheets = new List<ItemPickup>();

        internal CleaningJob(ScreeningSession session, int roomNumber)
        {
            Session = session;
            RoomNumber = roomNumber;
        }

        public ScreeningSession Session { get; }
        /// <summary>1부터 센 관 번호.</summary>
        public int RoomNumber { get; }
        /// <summary>아직 치우지 않았고 마감도 지나지 않았는지.</summary>
        public bool IsOpen { get; internal set; } = true;
        /// <summary>치울 것이 하나라도 나왔는지.</summary>
        public bool HadMess { get; internal set; }
        public int Remaining => Messes.Count + Sheets.Count;
        /// <summary>처음에 주어진 시간(게임 분).</summary>
        public float Limit { get; internal set; }
    }
}
