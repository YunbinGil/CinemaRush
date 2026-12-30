using System.Collections.Generic;

namespace CinemaRush.Core
{
    /// <summary>정산 화면의 특이사항에 남는 일. 돌발 이벤트와 점검 기능이 같은 값을 쓴다.</summary>
    public enum IncidentType
    {
        /// <summary>영사 고장.</summary>
        ProjectorFault,
        /// <summary>상영 중 점검(온도, 무전).</summary>
        ScreeningCheck,
        /// <summary>퇴장 후 좌석 청소.</summary>
        SeatCleaning,
        /// <summary>분실물.</summary>
        LostItem,
        /// <summary>길 잃은 손님.</summary>
        LostCustomer,
        /// <summary>컴플레인 리필.</summary>
        RefillComplaint,
        /// <summary>진상 손님.</summary>
        RudeCustomer,
        /// <summary>청불 검표(잡아냈거나 들여보낸 손님).</summary>
        AgeCheck,
        /// <summary>영업이 끝날 때 치우지 않은 쓰레기.</summary>
        LeftTrash,
        /// <summary>카운터에서 표를 산 손님.</summary>
        TicketSale,
    }

    /// <summary>사건 한 번의 결과.</summary>
    public readonly struct IncidentRecord
    {
        public IncidentRecord(IncidentType type, bool resolved, float stars, int reward, bool counted = true)
        {
            Type = type;
            Resolved = resolved;
            Stars = stars;
            Reward = reward;
            Counted = counted;
        }

        public IncidentType Type { get; }
        public bool Resolved { get; }
        /// <summary>이 사건으로 실제로 바뀐 평판.</summary>
        public float Stars { get; }
        /// <summary>받은 사례금(원).</summary>
        public int Reward { get; }
        /// <summary>건수로 세는지. 평판만 바꾼 기록이면 false.</summary>
        public bool Counted { get; }
    }

    /// <summary>하루 정산 결과. 정산 화면이 이것만 보고 그린다.</summary>
    public sealed class DayReport
    {
        private readonly IncidentRecord[] incidents;
        private readonly float[] lowStars;

        public DayReport(DayLedger ledger, float starsBefore, float starsAfter,
            int succeeded, int missed, int left, IncidentRecord[] incidents, float[] lowStars, bool closed)
        {
            Ledger = ledger;
            StarsBefore = starsBefore;
            StarsAfter = starsAfter;
            Succeeded = succeeded;
            Missed = missed;
            Left = left;
            this.incidents = incidents;
            this.lowStars = lowStars;
            Closed = closed;
        }

        public DayLedger Ledger { get; }
        public int Day => Ledger.Day;
        public float StarsBefore { get; }
        public float StarsAfter { get; }
        /// <summary>필수 품목을 모두 받아 간 주문 수.</summary>
        public int Succeeded { get; }
        /// <summary>품목이 빠진 채 받아 간 주문 수.</summary>
        public int Missed { get; }
        /// <summary>기다리다 떠난 주문 수.</summary>
        public int Left { get; }
        public IReadOnlyList<IncidentRecord> Incidents => incidents;
        /// <summary>폐점 기준보다 낮게 끝난 날이 오늘까지 이어진 평점. 오래된 날부터이고 오늘이 낮지 않으면 비어 있다.</summary>
        public IReadOnlyList<float> LowStars => lowStars;
        /// <summary>오늘 정산으로 폐점했는지.</summary>
        public bool Closed { get; }

        /// <summary>사건으로 바뀐 평판의 합.</summary>
        public float IncidentStars
        {
            get
            {
                float total = 0f;
                foreach (var incident in incidents) total += incident.Stars;
                return total;
            }
        }

        /// <summary>사건 몫을 뺀 나머지. 주문 결과로 바뀐 평판이다.</summary>
        public float OrderStars => StarsAfter - StarsBefore - IncidentStars;
    }
}
