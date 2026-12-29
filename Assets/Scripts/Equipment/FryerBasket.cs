using System;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 튀김기 바구니 하나. 바구니마다 따로 조리하는 설비라 두 개가 동시에 돌아간다.
    /// 재료를 든 채 [F]로 넣으면 바구니가 기름에 잠기고, 조리가 끝나면 [F]로 건진 뒤 [E]로 꺼낸다.
    /// 완료 후 유예 시간 안에 건지지 않으면 탄 결과물이 된다. 조리 중에는 건질 수 없다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class FryerBasket : Equipment, IInteractable, IFoodHolder
    {
        private enum Phase
        {
            Empty,
            Cooking,
            Ready,
            Burnt,
            Lifted,   // 건져 올려 꺼내기를 기다리는 중
        }

        [SerializeField] private FryerSettings settings;
        [SerializeField] private FryerOil oil;
        [Tooltip("기름 셰이더에서 이 바구니가 쓰는 번호(0 또는 1)")]
        [SerializeField, Range(0, 1)] private int oilSlot;
        [Tooltip("재료가 놓이는 자리. 바구니의 자식이라 함께 오르내린다")]
        [SerializeField] private Transform foodAnchor;

        private HighlightEffect highlight;
        private MachineReadyState ready;   // 튀김기 본체의 전원(바구니 두 개가 함께 쓴다)
        private Phase phase = Phase.Empty;
        private CookRecipe recipe;
        private ItemPickup food;
        private float timer;
        private Vector3 restPosition;
        private Vector3 dropOffset;          // 부모 로컬 공간에서 완전히 잠겼을 때의 이동량
        private float submerge;              // 0 = 올라온 상태, 1 = 잠김
        private Phase shownPhase = (Phase)(-1);
        private int shownSeconds = -2;

        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());
        public string KeyHint => phase == Phase.Lifted ? "E" : "F";

        public string Description => phase switch
        {
            Phase.Empty => "튀기기",
            Phase.Lifted => food != null && food.Item != null ? $"{food.DisplayName} 꺼내기" : "꺼내기",
            _ => "바구니 건지기",
        };

        public override string StatusText => phase switch
        {
            Phase.Cooking => "튀기는 중",
            Phase.Ready => "건지기!",
            Phase.Burnt => "탔어요! 건져서 버리기",
            Phase.Lifted => "꺼내기 대기",
            _ => "대기",
        };

        public override float TimerFill => phase switch
        {
            Phase.Cooking => Mathf.Clamp01(timer / recipe.CookSeconds),
            Phase.Ready => recipe.CanBurn ? Mathf.Clamp01(timer / recipe.BurnGraceSeconds) : 0f,
            _ => 0f,
        };

        public override int TimerSeconds =>
            (phase == Phase.Cooking || phase == Phase.Ready) && timer > 0f ? Mathf.CeilToInt(timer) : -1;

        public override bool TimerWarning => phase == Phase.Ready || phase == Phase.Burnt;

        // 튀기는 중에는 완성될 음식을, 그 뒤로는 바구니에 든 음식(익은 것·탄 것)을 보여 준다.
        public override Sprite ResultIcon =>
            phase == Phase.Cooking ? IconOf(recipe.Result)
            : food != null ? IconOf(food.Item) : null;

        private static Sprite IconOf(ItemData item) => item != null ? item.Icon : null;

        /// <summary>투입과 동시에 조리가 시작되므로 별도의 시작 스위치가 없다.</summary>
        public override bool StartWork() => false;

        private void Awake()
        {
            if (settings == null || foodAnchor == null)
            {
                Debug.LogError("FryerBasket: settings, foodAnchor 중 비어 있는 항목이 있습니다.", this);
                enabled = false;
                return;
            }

            ready = GetComponentInParent<MachineReadyState>();
            restPosition = transform.localPosition;
            Vector3 down = Vector3.down * settings.BasketDropDepth;
            dropOffset = transform.parent != null ? transform.parent.InverseTransformVector(down) : down;
        }

        public bool CanInteract(PlayerHands hands)
        {
            if (!enabled) return false;
            return phase switch
            {
                Phase.Empty => (ready == null || !ready.IsWarmingUp) && HeldRecipe(hands) != null,
                Phase.Ready or Phase.Burnt => true,
                Phase.Lifted => food != null,
                _ => false,
            };
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            switch (phase)
            {
                case Phase.Empty:
                    if (key != InteractKey.F) return false;
                    // 꺼져 있으면 이번 입력은 예열 시작에 쓰고, 재료는 손에 남는다.
                    if (ready != null && !ready.TryUse()) return true;
                    return TryLoad(player.Hands);
                case Phase.Ready:
                case Phase.Burnt:
                    if (key != InteractKey.F) return false;
                    SetPhase(Phase.Lifted);
                    return true;
                case Phase.Lifted:
                    return key == InteractKey.E && TryTake(player.Hands);
                default:
                    return false;
            }
        }

        // ─── 디버그 패널용 ──────────────────────────────────────────────────

        /// <summary>바구니를 비우고 재료를 새로 넣어 조리를 시작한다.</summary>
        public void DebugStartCooking(ItemData ingredient)
        {
            if (!enabled || ingredient == null || ingredient.Prefab == null
                || !ingredient.Prefab.TryGetComponent(out IFryable fryable) || fryable.FryRecipe == null) return;

            DebugClear();
            recipe = fryable.FryRecipe;
            Place(Instantiate(ingredient.Prefab).GetComponent<ItemPickup>());
            timer = recipe.CookSeconds;
            SetPhase(Phase.Cooking);
        }

        /// <summary>조리 시간을 건너뛰고 완료 상태(건지기 대기)로 만든다.</summary>
        public void DebugFinish(ItemData ingredient)
        {
            DebugStartCooking(ingredient);
            if (phase == Phase.Cooking) FinishCooking();
        }

        /// <summary>바로 태운다. 타지 않는 조리법이면 완료 상태에 머문다.</summary>
        public void DebugBurn(ItemData ingredient)
        {
            DebugFinish(ingredient);
            if (phase == Phase.Ready && recipe.CanBurn) Burn();
        }

        /// <summary>완료되었거나 탄 바구니를 건져 올린다. 조리 중에는 게임과 같이 건질 수 없다.</summary>
        public void DebugLift()
        {
            if (enabled && (phase == Phase.Ready || phase == Phase.Burnt)) SetPhase(Phase.Lifted);
        }

        /// <summary>바구니의 음식을 없애고 비운다.</summary>
        public void DebugClear() => DiscardFood();

        public Perishable HeldFood => food != null && food.TryGetComponent(out Perishable held) ? held : null;

        public override void ResetForNewDay() => DiscardFood();

        public void DiscardFood()
        {
            if (!enabled) return;
            if (food != null)
            {
                food.gameObject.SetActive(false);
                Destroy(food.gameObject);
                food = null;
            }
            SetPhase(Phase.Empty);
        }

        private void Update()
        {
            switch (phase)
            {
                case Phase.Cooking:
                    timer -= Time.deltaTime;
                    Progress = 1f - Mathf.Clamp01(timer / recipe.CookSeconds);
                    if (timer <= 0f) FinishCooking();
                    break;

                case Phase.Ready:
                    if (!recipe.CanBurn) break;
                    timer -= Time.deltaTime;
                    if (timer <= 0f) Burn();
                    break;
            }

            MoveBasket();
            RefreshDisplay();
        }

        private static CookRecipe HeldRecipe(PlayerHands hands)
        {
            ItemInstance main = hands != null ? hands.Inventory.MainSlot : null;
            return main != null && !Perishable.IsSpoiledFood(main.View) && main.View.TryGetComponent(out IFryable fryable)
                ? fryable.FryRecipe : null;
        }

        private bool TryLoad(PlayerHands hands)
        {
            CookRecipe next = HeldRecipe(hands);
            if (next == null || next.Result == null) return false;

            ItemInstance item = hands.ReleaseMain();
            recipe = next;
            Place(item.View.GetComponent<ItemPickup>());
            timer = recipe.CookSeconds;
            Progress = 0f;
            SetPhase(Phase.Cooking);
            return true;
        }

        private void FinishCooking()
        {
            Replace(recipe.Result);
            timer = recipe.BurnGraceSeconds;
            Progress = 1f;
            SetPhase(Phase.Ready);
        }

        private void Burn()
        {
            Replace(recipe.Burnt);
            SetPhase(Phase.Burnt);
        }

        private bool TryTake(PlayerHands hands)
        {
            if (food == null) return false;
            if (!hands.CanPickUp)
            {
                hands.NotifyBusy();
                return true;
            }
            if (!hands.TryPickUp(new ItemInstance(food.Item, food.gameObject))) return false;

            food = null;
            SetPhase(Phase.Empty);
            return true;
        }

        // 재료를 바구니에 담는다. 담겨 있는 동안에는 콜라이더를 꺼서 바구니가 조준을 받는다.
        private void Place(ItemPickup pickup)
        {
            food = pickup;
            pickup.gameObject.SetActive(true);
            pickup.OnPicked();
            Transform view = pickup.transform;
            view.SetParent(foodAnchor, false);
            view.localPosition = Vector3.zero;
            view.localRotation = Quaternion.identity;
        }

        // 조리 결과물 프리팹으로 바꿔 놓는다.
        private void Replace(ItemData data)
        {
            if (data == null || data.Prefab == null || !data.Prefab.TryGetComponent(out ItemPickup _))
            {
                Debug.LogError("FryerBasket: 조리 결과물의 프리팹(ItemPickup 포함)이 없습니다.", this);
                return;
            }

            if (food != null)
            {
                food.gameObject.SetActive(false);
                Destroy(food.gameObject);
            }
            Place(Instantiate(data.Prefab).GetComponent<ItemPickup>());
        }

        private void SetPhase(Phase next)
        {
            phase = next;
            if (next == Phase.Empty || next == Phase.Burnt) Progress = 0f;

            SetState(next switch
            {
                Phase.Cooking => EquipState.Working,
                Phase.Empty => EquipState.Idle,
                _ => EquipState.Done,
            });
            if (oil != null)
                oil.SetBoil(oilSlot, foodAnchor.position, next == Phase.Cooking ? settings.CookingBoil : 0f);
            RefreshDisplay();
        }

        private void MoveBasket()
        {
            float target = phase == Phase.Cooking || phase == Phase.Ready || phase == Phase.Burnt ? 1f : 0f;
            if (Mathf.Approximately(submerge, target)) return;

            submerge = Mathf.MoveTowards(submerge, target, Time.deltaTime / settings.BasketMoveSeconds);
            transform.localPosition = restPosition + dropOffset * Mathf.SmoothStep(0f, 1f, submerge);
        }

        // 단계나 남은 초가 바뀔 때만 알린다. 링과 현황판은 이 알림을 받아 갱신한다.
        private void RefreshDisplay()
        {
            int seconds = TimerSeconds;
            if (phase == shownPhase && seconds == shownSeconds) return;
            shownPhase = phase;
            shownSeconds = seconds;
            NotifyDisplayChanged();
        }
    }
}
