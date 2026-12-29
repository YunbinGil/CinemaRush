namespace CinemaRush.Core
{
    /// <summary>하루 진행 단계. 영업 마감 청소는 없으므로 종료 시각이 되면 퇴근을 기다린다. 순서: Prep → Open → Closing → Settlement → Prep.</summary>
    public enum DayState
    {
        /// <summary>영업 준비. 시계는 멈춰 있다.</summary>
        Prep,
        /// <summary>영업 중. 시계가 흐른다.</summary>
        Open,
        /// <summary>영업 종료. 시계는 멈춰 있고, 출근 기계에서 퇴근하면 정산한다.</summary>
        Closing,
        /// <summary>일일 정산. 시계는 멈춰 있다.</summary>
        Settlement,
    }
}
