namespace CinemaRush.Core
{
    /// <summary>하루 진행 단계. 영업 마감 청소는 없으므로 종료 시각에 바로 정산으로 넘어간다.</summary>
    public enum DayState
    {
        /// <summary>영업 준비. 시계는 멈춰 있다.</summary>
        Prep,
        /// <summary>영업 중. 시계가 흐른다.</summary>
        Open,
        /// <summary>일일 정산. 시계는 멈춰 있다.</summary>
        Settlement,
    }
}
