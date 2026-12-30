using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;
using UnityEngine.Serialization;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 상영관이나 화장실 입구의 문. 길 잃은 손님을 데려왔을 때만 문을 조준해 [E]로 안내를 끝낸다.
    /// 문 자리를 덮는 트리거 콜라이더에 붙이므로 사람을 막지 않고, 평소의 문 조작도 가리지 않는다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect), typeof(BoxCollider))]
    public class EntranceDoor : MonoBehaviour, IInteractable, IAimTrigger
    {
        [SerializeField] private LostCustomerManager lostCustomers;
        [Tooltip("관 순번(0부터). 화장실이면 -1")]
        [SerializeField] private int room;
        [Header("화장실 문에서만 쓴다")]
        [Tooltip("손님이 문을 열기 전에 서는 자리")]
        [SerializeField, FormerlySerializedAs("inside")] private Transform front;
        [Tooltip("문을 지나 들어가는 자리")]
        [SerializeField] private Transform behind;
        [SerializeField] private CabinetDoors door;
        [SerializeField] private string description = "1관 안내";

        private HighlightEffect highlight;

        public string KeyHint => "E";
        public string Description => description;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        public bool CanInteract(PlayerHands hands) => lostCustomers.CanArrive(transform.position);

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.E || !CanInteract(player.Hands)) return false;
            lostCustomers.Arrive(room, front, behind, door);
            return true;
        }
    }
}
