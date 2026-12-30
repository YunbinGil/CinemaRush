using CinemaRush.Data;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 월드에 놓인 물건. [E]로 집어 손에 들 수 있다.
    /// 잠긴 트레이(<see cref="Tray.Locked"/>) 위의 물건은 줍거나 합칠 수 없다.
    /// 손에 든 물건과 조합되는 물건(<see cref="ICombinable"/>)이면 [F]로 합친다.
    /// 들려 있는 동안에는 콜라이더와 물리를 꺼서 조준 레이를 가리거나 밀치지 않게 한다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class ItemPickup : MonoBehaviour, IInteractable, ICarryable
    {
        [SerializeField] private ItemData item;

        private HighlightEffect highlight;
        private Collider[] colliders;
        private ICombinable combinable;
        private bool combineReady;
        private Packaged packaged;
        private IOwnPickupName ownName;
        private RefillUnit refill;
        private bool unwrapReady;          // [F] 뜯기와 [E] 줍기를 두 줄로 함께 안내한다
        private string unwrapDescription;
        private IClickable clickable;
        private string clickDescription;
        private bool clickOrPick;          // 좌클릭과 [E]를 두 줄로 함께 안내한다
        private string clickOrPickSource;
        private string clickOrPickDescription;
        private string spoiledName;
        private string pickUpName;
        private string pickUpDescription;

        public ItemData Item => item;
        public string KeyHint => combineReady ? "F" : unwrapReady ? "F\nE" : clickOrPick ? "좌클릭\nE"
            : clickDescription != null ? "좌클릭" : "E";
        public string Description => combineReady ? combinable.CombineDescription
            : unwrapReady ? unwrapDescription
            : clickOrPick ? clickOrPickDescription : clickDescription ?? PickUpDescription;

        /// <summary>화면에 보여 줄 이름. 상한 음식은 앞에 표시한다.</summary>
        public string DisplayName => item == null ? string.Empty
            : !Perishable.IsSpoiledFood(gameObject) ? item.DisplayName
            : spoiledName ??= $"상한 {item.DisplayName}";

        private string PickUpDescription
        {
            get
            {
                if (item == null) return "줍기";
                string name = ownName?.PickupName ?? DisplayName;
                if (pickUpName != name)
                {
                    pickUpName = name;
                    pickUpDescription = item.Kind == ItemKind.Refill ? $"{name} 들기" : $"{name} 줍기";
                }
                return pickUpDescription;
            }
        }

        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void Awake()
        {
            combinable = GetComponent<ICombinable>();
            packaged = GetComponent<Packaged>();
            ownName = GetComponent<IOwnPickupName>();
            refill = GetComponent<RefillUnit>();
            clickable = GetComponent<IClickable>();
            colliders = GetComponentsInChildren<Collider>(true);   // 나중에 켜지는 부품(뚜껑 등)도 포함
            if (item != null && item.ShelfLifeSeconds > 0f) StartFreshness(item.ShelfLifeSeconds);
        }

        public bool CanInteract(PlayerHands hands)
        {
            if (refill != null && refill.Covered) return false;
            clickDescription = clickable?.ClickDescription;
            bool locked = IsLocked;
            combineReady = !locked && combinable != null && combinable.CanCombine(hands);
            clickOrPick = !locked && clickDescription != null;
            unwrapReady = !locked && packaged != null && item != null;
            if (unwrapReady && unwrapDescription == null) unwrapDescription = $"봉지 뜯기\n{item.DisplayName} 줍기";
            // 호버 UI가 매 프레임 읽으므로 설명이 바뀔 때만 문자열을 만든다.
            if (clickOrPick && clickOrPickSource != clickDescription)
            {
                clickOrPickSource = clickDescription;
                clickOrPickDescription = clickDescription + "\n줍기";
            }
            // 잠긴 물건은 누를 수 있는 것(빌지)만 반응한다.
            return item != null && (!locked || clickDescription != null);
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key == InteractKey.Click && clickable?.ClickDescription != null)
            {
                clickable.Click();
                return true;
            }
            if (IsLocked) return false;
            if (key == InteractKey.F && combinable != null && combinable.CanCombine(player.Hands))
            {
                combinable.Combine(player.Hands);
                return true;
            }
            if (key == InteractKey.F && packaged != null)
            {
                packaged.UnwrapPlaced();
                return true;
            }
            if (key != InteractKey.E) return false;

            if (!player.Hands.CanPickUp)
            {
                player.Hands.NotifyBusy();
                return true;
            }
            return player.Hands.TryPickUp(new ItemInstance(item, gameObject));
        }

        private bool IsLocked =>
            transform.parent != null && transform.parent.TryGetComponent(out Tray tray) && tray.Locked;

        /// <summary>조합 등으로 물건의 품목이 바뀔 때.</summary>
        public void SetItem(ItemData next)
        {
            item = next;
            spoiledName = null;
            // 트레이에 올려 둔 채로 바뀌면 수량을 다시 센다.
            if (transform.parent != null && transform.parent.TryGetComponent(out Tray tray)) tray.Refresh();
        }

        /// <summary>신선도를 새로 시작한다. 조합 결과물은 재료의 제한 시간을 여기로 넘겨받는다.</summary>
        public void StartFreshness(float shelfLife)
        {
            if (!TryGetComponent(out Perishable food)) food = gameObject.AddComponent<Perishable>();
            food.Begin(shelfLife);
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
