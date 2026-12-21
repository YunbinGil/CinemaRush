using CinemaRush.Player;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 플레이어가 바라보고 조작할 수 있는 모든 대상(설비, 픽업존, 집기)의 공통 인터페이스.
    /// 콜라이더가 있는 오브젝트 또는 그 부모에 구현 컴포넌트를 붙인다.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>지금 손 상태에서 상호작용이 가능한지. false면 강조와 힌트가 뜨지 않는다.</summary>
        bool CanInteract(PlayerHands hands);

        /// <summary>상호작용 실행. 조작 키 입력 시 <see cref="PlayerInteractor"/>가 호출한다.</summary>
        void Interact(PlayerInteractor player);

        /// <summary>호버 UI에 표시할 조작 키 (예: "E").</summary>
        string KeyHint { get; }

        /// <summary>호버 UI에 표시할 기능 설명 (예: "팝퍼기 전원 켜기").</summary>
        string Description { get; }

        /// <summary>Emission 강조 대상. 강조가 필요 없으면 null.</summary>
        HighlightEffect Highlight { get; }
    }
}
