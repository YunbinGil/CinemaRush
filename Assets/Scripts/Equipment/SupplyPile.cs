using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 컵·통·음료를 쌓은 재고 더미. [E]를 누를 때마다 하나를 꺼내 손에 들고 재고를 1개 차감한다.
    /// 쓰지 않은 것을 손(메인)에 들고 [F]를 누르면 다시 넣고 재고를 1개 되돌린다.
    /// 쌓인 모양은 남은 재고에 따라 <see cref="StockPileSettings"/>의 단계로 보인다.
    /// 아직 해금하지 않은 메뉴는 보이기만 하고 꺼낼 수 없다.
    /// 재고 관리자가 없는 씬에서는 재고 검사를 하지 않는다(디버그용).
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class SupplyPile : MonoBehaviour, IInteractable
    {
        [Tooltip("꺼낼 품목. 프리팹(ItemPickup 포함)과 재고 설정 항목이 있어야 한다")]
        [SerializeField] private ItemData item;
        [SerializeField] private StockPileSettings settings;
        [Tooltip("더미를 이루는 모양. 처음 놓이는 것부터 순서대로(뒤에서부터 사라진다)")]
        [SerializeField] private GameObject[] pile;

        private HighlightEffect highlight;
        private StockManager stock;
        private string takeDescription;
        private string putDescription;
        private string lockedDescription;
        private bool holdingSame;

        public string KeyHint => holdingSame ? "F" : "E";
        public string Description => holdingSame ? putDescription
            : MenuUnlocks.IsUnlocked(item) ? takeDescription : lockedDescription;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void Awake()
        {
            if (settings == null || item == null || item.Prefab == null || !item.Prefab.TryGetComponent(out ItemPickup _))
            {
                Debug.LogError("SupplyPile: 설정·품목이 비었거나 품목 프리팹(ItemPickup 포함)이 없습니다.", this);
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
            holdingSame = IsHoldingUnused(hands);
            return enabled;
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (!enabled) return false;

            PlayerHands hands = player.Hands;
            if (key == InteractKey.F) return TryPutBack(hands);
            if (key != InteractKey.E) return false;
            if (!MenuUnlocks.IsUnlocked(item)) return true;   // 잠긴 메뉴: 키만 소비
            if (!hands.CanPickUp)
            {
                hands.NotifyBusy();
                return true;
            }
            if (stock != null && !stock.TryConsume(item)) return true;   // 재고 없음: 키만 소비

            GameObject taken = Instantiate(item.Prefab);
            hands.TryPickUp(new ItemInstance(item, taken));
            return true;
        }

        // 팝콘을 조금이라도 담은 통은 되돌릴 수 없다. 뚜껑을 덮은 컵은 품목이 바뀌므로 품목 비교에서 걸러진다.
        private bool IsHoldingUnused(PlayerHands hands)
        {
            if (hands == null || !hands.HasMainItem || hands.Inventory.MainSlot.Data != item) return false;
            return !hands.Inventory.MainSlot.View.TryGetComponent(out PopcornBucket bucket)
                || (bucket.Fill <= 0f && !bucket.IsBusy);
        }

        private bool TryPutBack(PlayerHands hands)
        {
            if (!IsHoldingUnused(hands)) return false;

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
            if (item == null || settings == null) return;

            int count = stock != null ? stock.GetCount(item) : -1;
            int visible = count < 0 ? pile.Length : settings.VisibleCount(count, pile.Length);
            for (int i = 0; i < pile.Length; i++)
                if (pile[i] != null) pile[i].SetActive(i < visible);

            lockedDescription = $"{item.DisplayName} (메뉴 해금 필요)";
            putDescription = $"{item.DisplayName} 넣기";
            takeDescription = count == 0 ? $"{item.DisplayName} 재고 없음"
                : count > 0 ? $"{item.DisplayName} 꺼내기 (재고 {count})"
                : $"{item.DisplayName} 꺼내기";
        }
    }
}
