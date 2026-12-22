using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 소스 통의 한 칸. [E]를 누를 때마다 패킷을 하나 꺼내 손에 들고 재고를 1개 차감한다.
    /// 같은 소스를 손(메인)에 들고 [F]를 누르면 다시 넣고 재고를 1개 되돌린다.
    /// 칸에 쌓인 더미는 남은 재고만큼만 보인다(더미 모양 수가 상한).
    /// 재고 관리자가 없는 씬에서는 재고 검사를 하지 않는다(디버그용).
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class SauceBin : MonoBehaviour, IInteractable
    {
        [Tooltip("꺼낼 소스. 프리팹(ItemPickup 포함)과 재고 설정 항목이 있어야 한다")]
        [SerializeField] private ItemData item;
        [Tooltip("더미를 이루는 패킷 모양. 아래에서부터 순서대로")]
        [SerializeField] private GameObject[] pile;

        private HighlightEffect highlight;
        private StockManager stock;
        private string takeDescription;
        private string putDescription;
        private bool holdingSame;

        public string KeyHint => holdingSame ? "F" : "E";
        public string Description => holdingSame ? putDescription : takeDescription;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void Awake()
        {
            if (item == null || item.Prefab == null || !item.Prefab.TryGetComponent(out ItemPickup _))
            {
                Debug.LogError("SauceBin: 품목이 비었거나 프리팹(ItemPickup 포함)이 없습니다.", this);
                enabled = false;
            }
        }

        // StockManager 가 Awake 에서 준비된 뒤에 읽어야 하므로 Start 에서 구독한다.
        private void Start()
        {
            stock = StockManager.Instance;
            if (stock != null) stock.OnStockChanged += OnStockChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (stock != null) stock.OnStockChanged -= OnStockChanged;
        }

        public bool CanInteract(PlayerHands hands)
        {
            holdingSame = IsHolding(hands);
            return enabled;
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (!enabled) return false;

            PlayerHands hands = player.Hands;
            if (key == InteractKey.F) return TryPutBack(hands);
            if (key != InteractKey.E) return false;
            if (!hands.CanPickUp)
            {
                hands.NotifyBusy();
                return true;
            }
            if (stock != null && !stock.TryConsume(item)) return true;   // 재고 없음: 키만 소비

            GameObject packet = Instantiate(item.Prefab);
            hands.TryPickUp(new ItemInstance(item, packet));
            return true;
        }

        private bool IsHolding(PlayerHands hands) =>
            hands != null && hands.HasMainItem && hands.Inventory.MainSlot.Data == item;

        private bool TryPutBack(PlayerHands hands)
        {
            if (!IsHolding(hands)) return false;

            hands.ConsumeMain();
            if (stock != null) stock.TryReturn(item);
            return true;
        }

        private void OnStockChanged(ItemData changed, int count)
        {
            if (changed == item) Refresh();
        }

        private void Refresh()
        {
            if (item == null) return;

            int count = stock != null ? stock.GetCount(item) : -1;
            for (int i = 0; i < pile.Length; i++)
                if (pile[i] != null) pile[i].SetActive(count < 0 || i < count);

            putDescription = $"{item.DisplayName} 넣기";
            takeDescription = count == 0 ? $"{item.DisplayName} 재고 없음"
                : count > 0 ? $"{item.DisplayName} 꺼내기 (재고 {count})"
                : $"{item.DisplayName} 꺼내기";
        }
    }
}
