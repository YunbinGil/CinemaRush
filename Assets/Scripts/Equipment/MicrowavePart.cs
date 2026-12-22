using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>전자레인지에서 따로 조준해 조작하는 부분.</summary>
    public enum MicrowavePartRole
    {
        /// <summary>문: 여닫는다([F]).</summary>
        Door,
        /// <summary>시작 버튼([좌클릭]). 팝퍼기 스위치와 같은 조작.</summary>
        Button,
        /// <summary>내부: 음식을 넣고([F]) 꺼낸다([E]).</summary>
        Inside,
    }

    /// <summary>전자레인지의 문·버튼·내부 콜라이더에 붙는 상호작용 중계. 판단은 <see cref="Microwave"/>가 한다.</summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class MicrowavePart : MonoBehaviour, IInteractable
    {
        [SerializeField] private MicrowavePartRole role;
        [Tooltip("비워두면 부모에서 찾는다")]
        [SerializeField] private Microwave owner;

        private HighlightEffect highlight;

        public string KeyHint => owner != null ? owner.PartKeyHint(role) : "F";
        public string Description => owner != null ? owner.PartDescription(role) : string.Empty;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void Awake()
        {
            if (owner == null) owner = GetComponentInParent<Microwave>();
        }

        public bool CanInteract(PlayerHands hands) => owner != null && owner.CanInteractPart(role, hands);

        public bool Interact(PlayerInteractor player, InteractKey key) =>
            owner != null && owner.InteractPart(role, player, key);
    }
}
