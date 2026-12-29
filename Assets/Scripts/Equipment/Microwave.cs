using System.Collections;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 전자레인지. 문을 열고([F]) 재료를 원판에 올린 뒤([F]) 문을 닫고 버튼([좌클릭])을 누르면
    /// 조명이 켜지고 원판이 돌며, 레시피의 시간이 지나면 결과물이 된다. 타지 않는다.
    /// 조리 중에는 문이 잠긴다. 문·버튼·내부는 각각 <see cref="MicrowavePart"/>가 조준을 받아 전달한다.
    /// </summary>
    public class Microwave : Equipment, IFoodHolder
    {
        [SerializeField] private MicrowaveSettings settings;
        [Tooltip("경첩 위치에 피벗이 있는 문")]
        [SerializeField] private Transform door;
        [Tooltip("원판의 중심에 둔 회전축. 원판 모양과 음식 자리가 자식이다")]
        [SerializeField] private Transform turntable;
        [Tooltip("원판 윗면 중앙. 음식 바닥이 여기에 닿는다")]
        [SerializeField] private Transform foodAnchor;
        [Tooltip("조리 중에만 켜는 조명(발광 판과 광원)")]
        [SerializeField] private GameObject cookLight;
        [Tooltip("눌리는 시작 버튼 모양")]
        [SerializeField] private Transform button;

        private ItemPickup food;
        private CookRecipe recipe;       // 진행 중인 조리법
        private float timer;
        private bool doorOpen;
        private float doorAmount;        // 0 = 닫힘, 1 = 열림
        private Quaternion doorClosed;
        private Vector3 buttonRest;
        private Coroutine pressing;
        private bool finished;           // 안의 음식이 조리를 마쳤는지
        private int shownSeconds = -2;
        private EquipState shownState = (EquipState)(-1);
        private bool shownEmpty;

        public bool IsDoorOpen => doorOpen;
        /// <summary>원판에 음식이 있는지(신선도가 없는 재료 포함).</summary>
        public bool HasFood => food != null;
        private bool Cooking => State == EquipState.Working;

        public override string StatusText => Cooking ? "데우는 중"
            : finished ? "완료! 꺼내기"
            : food != null ? "재료 투입됨"
            : "대기";

        public override float TimerFill => Cooking ? Mathf.Clamp01(timer / recipe.CookSeconds) : 0f;
        public override int TimerSeconds => Cooking && timer > 0f ? Mathf.CeilToInt(timer) : -1;

        public override Sprite ResultIcon =>
            Cooking ? (recipe.Result != null ? recipe.Result.Icon : null)
            : finished && food != null && food.Item != null ? food.Item.Icon : null;

        private void Awake()
        {
            if (settings == null || door == null || turntable == null || foodAnchor == null)
            {
                Debug.LogError("Microwave: settings, door, turntable, foodAnchor 중 비어 있는 항목이 있습니다.", this);
                enabled = false;
                return;
            }

            doorClosed = door.localRotation;
            if (button != null) buttonRest = button.localPosition;
            if (cookLight != null) cookLight.SetActive(false);
        }

        private void Update()
        {
            if (Cooking)
            {
                timer -= Time.deltaTime;
                Progress = 1f - Mathf.Clamp01(timer / recipe.CookSeconds);
                turntable.Rotate(Vector3.up, settings.TurntableDegreesPerSecond * Time.deltaTime, Space.World);
                if (timer <= 0f) Finish();
            }

            MoveDoor();
            RefreshDisplay();
        }

        /// <summary>버튼을 누른 것과 같다. 문이 닫혀 있고 조리할 재료가 있어야 시작한다.</summary>
        public override bool StartWork()
        {
            if (!enabled || doorOpen || Cooking || finished) return false;
            CookRecipe next = RecipeOf(food);
            if (next == null || next.Result == null) return false;

            recipe = next;
            timer = recipe.CookSeconds;
            Progress = 0f;
            SetState(EquipState.Working);
            if (cookLight != null) cookLight.SetActive(true);
            RefreshDisplay();
            return true;
        }

        // ─── 디버그 패널용 ──────────────────────────────────────────────────

        /// <summary>안을 비우고 재료를 새로 넣은 뒤 문을 닫고 돌린다.</summary>
        public void DebugStartCooking(ItemData ingredient)
        {
            if (!enabled || ingredient == null || ingredient.Prefab == null
                || !ingredient.Prefab.TryGetComponent(out IMicrowavable _)) return;

            DebugClear();
            doorOpen = false;
            Place(Instantiate(ingredient.Prefab).GetComponent<ItemPickup>());
            StartWork();
        }

        /// <summary>문을 닫은 채 재료만 넣어 둔다.</summary>
        public void DebugLoad(ItemData ingredient)
        {
            if (!enabled || ingredient == null || ingredient.Prefab == null
                || !ingredient.Prefab.TryGetComponent(out IMicrowavable _)) return;

            DebugClear();
            doorOpen = false;
            Place(Instantiate(ingredient.Prefab).GetComponent<ItemPickup>());
            RefreshDisplay();
        }

        /// <summary>조리 시간을 건너뛰고 완료 상태로 만든다.</summary>
        public void DebugFinish(ItemData ingredient)
        {
            DebugStartCooking(ingredient);
            if (!Cooking) return;
            Finish();
            RefreshDisplay();
        }

        /// <summary>안의 음식을 없애고 대기 상태로 되돌린다.</summary>
        public void DebugClear() => DiscardFood();

        public Perishable HeldFood => food != null && food.TryGetComponent(out Perishable held) ? held : null;

        public override void ResetForNewDay()
        {
            doorOpen = false;
            DiscardFood();
        }

        public void DiscardFood()
        {
            if (!enabled) return;
            if (food != null)
            {
                food.gameObject.SetActive(false);
                Destroy(food.gameObject);
                food = null;
            }
            if (cookLight != null) cookLight.SetActive(false);
            finished = false;
            Progress = 0f;
            SetState(EquipState.Idle);
            RefreshDisplay();
        }

        private void Finish()
        {
            if (cookLight != null) cookLight.SetActive(false);

            ItemData result = recipe.Result;
            if (result.Prefab != null && result.Prefab.TryGetComponent(out ItemPickup _))
            {
                food.gameObject.SetActive(false);
                Destroy(food.gameObject);
                Place(Instantiate(result.Prefab).GetComponent<ItemPickup>());
            }
            else Debug.LogError("Microwave: 조리 결과물의 프리팹(ItemPickup 포함)이 없습니다.", this);

            finished = true;
            Progress = 1f;
            SetState(EquipState.Done);
        }

        // ─── 부품 조작 ───────────────────────────────────────────────────────

        public bool CanInteractPart(MicrowavePartRole role, PlayerHands hands)
        {
            if (!enabled) return false;
            switch (role)
            {
                case MicrowavePartRole.Door: return !Cooking;
                case MicrowavePartRole.Button: return !doorOpen && !Cooking && !finished && RecipeOf(food) != null;
                case MicrowavePartRole.Inside: return doorOpen && (food != null || HeldRecipe(hands) != null);
                default: return false;
            }
        }

        public bool InteractPart(MicrowavePartRole role, PlayerInteractor player, InteractKey key)
        {
            if (!CanInteractPart(role, player.Hands)) return false;
            switch (role)
            {
                case MicrowavePartRole.Door:
                    if (key != InteractKey.F) return false;
                    doorOpen = !doorOpen;
                    return true;
                case MicrowavePartRole.Button:
                    if (key != InteractKey.Click) return false;
                    Press();
                    return StartWork();
                default:
                    if (food == null) return key == InteractKey.F && TryLoad(player.Hands);
                    return key == InteractKey.E && TryTake(player.Hands);
            }
        }

        public string PartKeyHint(MicrowavePartRole role) =>
            role == MicrowavePartRole.Button ? "좌클릭"
            : role == MicrowavePartRole.Inside && food != null ? "E" : "F";

        public string PartDescription(MicrowavePartRole role) => role switch
        {
            MicrowavePartRole.Door => doorOpen ? "문 닫기" : "문 열기",
            MicrowavePartRole.Button => "전자레인지 돌리기",
            _ => food == null ? "전자레인지에 넣기"
                : food.Item != null ? $"{food.DisplayName} 꺼내기" : "꺼내기",
        };

        private static CookRecipe RecipeOf(ItemPickup pickup) =>
            pickup != null && !Perishable.IsSpoiledFood(pickup.gameObject) && pickup.TryGetComponent(out IMicrowavable item)
                ? item.MicrowaveRecipe : null;

        private static CookRecipe HeldRecipe(PlayerHands hands)
        {
            ItemInstance main = hands != null ? hands.Inventory.MainSlot : null;
            return main != null && !Perishable.IsSpoiledFood(main.View) && main.View.TryGetComponent(out IMicrowavable item)
                ? item.MicrowaveRecipe : null;
        }

        private bool TryLoad(PlayerHands hands)
        {
            if (HeldRecipe(hands) == null) return false;

            ItemInstance item = hands.ReleaseMain();
            finished = false;
            Place(item.View.GetComponent<ItemPickup>());
            RefreshDisplay();
            return true;
        }

        private bool TryTake(PlayerHands hands)
        {
            if (!hands.CanPickUp)
            {
                hands.NotifyBusy();
                return true;
            }
            if (!hands.TryPickUp(new ItemInstance(food.Item, food.gameObject))) return false;

            food = null;
            finished = false;
            Progress = 0f;
            SetState(EquipState.Idle);
            RefreshDisplay();
            return true;
        }

        // 음식을 원판 위에 놓는다. 담겨 있는 동안에는 콜라이더를 꺼서 내부가 조준을 받는다.
        private void Place(ItemPickup pickup)
        {
            food = pickup;
            pickup.gameObject.SetActive(true);
            pickup.OnPicked();
            Transform view = pickup.transform;
            view.SetParent(foodAnchor, false);
            view.localPosition = Vector3.zero;
            view.localRotation = Quaternion.identity;
            view.position += foodAnchor.position - ItemCombiner.BottomCenter(pickup.gameObject);
        }

        // ─── 연출 ───────────────────────────────────────────────────────────

        private void MoveDoor()
        {
            float target = doorOpen ? 1f : 0f;
            if (Mathf.Approximately(doorAmount, target)) return;

            doorAmount = Mathf.MoveTowards(doorAmount, target, Time.deltaTime / settings.DoorMoveSeconds);
            door.localRotation = doorClosed
                * Quaternion.Euler(0f, settings.DoorOpenAngle * Mathf.SmoothStep(0f, 1f, doorAmount), 0f);
        }

        private void Press()
        {
            if (button == null) return;
            if (pressing != null) StopCoroutine(pressing);
            pressing = StartCoroutine(PressMotion());
        }

        private IEnumerator PressMotion()
        {
            // 버튼의 +Z가 앞(플레이어 쪽)이다. 뒤로 들어갔다 돌아온다.
            Vector3 back = -button.forward * settings.ButtonPressDepth;
            if (button.parent != null) back = button.parent.InverseTransformVector(back);

            for (float t = 0f; t < 1f; t += Time.deltaTime / settings.ButtonPressSeconds)
            {
                button.localPosition = buttonRest + back * Mathf.Sin(t * Mathf.PI);
                yield return null;
            }
            button.localPosition = buttonRest;
            pressing = null;
        }

        // 상태·남은 초·내용물이 바뀔 때만 알린다.
        private void RefreshDisplay()
        {
            int seconds = TimerSeconds;
            bool empty = food == null;
            if (State == shownState && seconds == shownSeconds && empty == shownEmpty) return;
            shownState = State;
            shownSeconds = seconds;
            shownEmpty = empty;
            NotifyDisplayChanged();
        }
    }
}
