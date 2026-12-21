namespace CinemaRush.Kitchen
{
    /// <summary>팝퍼기의 세부 단계. 공통 상태(<see cref="EquipState"/>)로는 Empty·Loaded·Cleaning이 Idle/Working으로 묶인다.</summary>
    public enum PopperPhase
    {
        /// <summary>비어 있음. 옥수수를 넣을 수 있다.</summary>
        Empty,
        /// <summary>솥에 옥수수가 들어 있음. 스위치로 조리를 시작한다.</summary>
        Loaded,
        /// <summary>조리 중(기본 18초).</summary>
        Cooking,
        /// <summary>조리 완료. 유예 시간(기본 15초) 안에 전원을 꺼야 한다.</summary>
        Ready,
        /// <summary>전원을 제때 꺼서 완성된 팝콘이 기계 안에 있음.</summary>
        Popped,
        /// <summary>유예 시간이 지나 탄 팝콘이 기계 안에 있음. 청소가 필요하다.</summary>
        Burnt,
        /// <summary>탄 팝콘 청소 중.</summary>
        Cleaning,
    }
}
