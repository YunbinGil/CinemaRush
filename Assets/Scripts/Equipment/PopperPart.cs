using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>팝퍼기에서 따로 조준해 조작하는 부분.</summary>
    public enum PopperPartRole
    {
        /// <summary>솥: 옥수수 컵을 넣는다([F]).</summary>
        Pot,
        /// <summary>스위치: 조리 시작·전원 끄기([좌클릭]).</summary>
        Switch,
        /// <summary>기계 내부: 탄 팝콘 청소([E]).</summary>
        Inside,
    }

    /// <summary>
    /// 팝퍼기의 솥·스위치·내부처럼 콜라이더가 따로인 부분에 붙는 상호작용 중계 컴포넌트.
    /// 실제 판단은 모두 부모의 <see cref="Popper"/>가 한다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class PopperPart : MonoBehaviour, IInteractable, IHeldItemAction
    {
        [SerializeField] private PopperPartRole role;
        [Tooltip("비워두면 부모에서 찾는다")]
        [SerializeField] private Popper owner;

        private HighlightEffect highlight;

        public string KeyHint => owner != null ? owner.PartKeyHint(role) : "E";
        public string Description => owner != null ? owner.PartDescription(role) : string.Empty;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        // [F]는 솥에 붓기와 팝콘통 퍼담기로, 둘 다 든 물건이 움직인다.
        public bool UsesHeldItem(InteractKey key) => key == InteractKey.F;

        private void Awake()
        {
            if (owner == null) owner = GetComponentInParent<Popper>();
        }

        public bool CanInteract(PlayerHands hands) => owner != null && owner.CanInteractPart(role, hands);

        public bool Interact(PlayerInteractor player, InteractKey key) =>
            owner != null && owner.InteractPart(role, player, key);
    }
}
