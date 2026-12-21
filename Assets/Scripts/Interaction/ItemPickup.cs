using CinemaRush.Data;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 월드에 놓인 물건. [E]로 집어 손에 들 수 있다.
    /// 들려 있는 동안에는 콜라이더와 물리를 꺼서 조준 레이를 가리거나 밀치지 않게 한다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class ItemPickup : MonoBehaviour, IInteractable, ICarryable
    {
        [SerializeField] private ItemData item;

        private HighlightEffect highlight;
        private Collider[] colliders;

        public string KeyHint => "E";
        public string Description => item != null ? $"{item.DisplayName} 줍기" : "줍기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void Awake()
        {
            colliders = GetComponentsInChildren<Collider>();
        }

        public bool CanInteract(PlayerHands hands) => item != null;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.E) return false;

            if (!player.Hands.CanPickUp)
            {
                player.Hands.NotifyBusy();
                return true;
            }
            return player.Hands.TryPickUp(new ItemInstance(item, gameObject));
        }

        public void OnPicked() => SetPhysical(false);

        public void OnDropped() => SetPhysical(true);

        private void SetPhysical(bool enabled)
        {
            foreach (var c in colliders) c.enabled = enabled;
            // 버려질 때 PlayerHands 가 Rigidbody 를 붙일 수 있으므로 매번 찾는다.
            if (!TryGetComponent(out Rigidbody body)) return;

            // 떨어지던 중에 주워도 남은 속도가 다음 내려놓기에 이어지지 않게 한다.
            if (!enabled && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = !enabled;
        }
    }
}
