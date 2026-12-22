namespace CinemaRush.Interaction
{
    /// <summary>
    /// 대상에게 전달되는 조작 키. 키별 의미는 기획서 9절을 따른다.
    /// R(슬롯 교환), Q(취소)는 손이 직접 처리하므로 대상에게 전달되지 않는다.
    /// </summary>
    public enum InteractKey
    {
        /// <summary>일반 상호작용(줍기, 조사, 살펴보기).</summary>
        E,
        /// <summary>특수 조작과 확정(열기, 넣기, 착용, 조리 시작).</summary>
        F,
        /// <summary>내려놓기와 설치.</summary>
        C,
        /// <summary>자세히 보기.</summary>
        V,
        /// <summary>마우스 좌클릭(스위치·버튼 누르기: 팝콘 튀기기, 전원 끄기 등).</summary>
        Click,
        /// <summary>버리기. 대상이 받지 않으면 손의 물건을 던진다.</summary>
        T,
    }
}
