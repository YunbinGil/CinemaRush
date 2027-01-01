using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.Player
{
    /// <summary>
    /// 화면 중앙 레이캐스트로 상호작용 대상을 찾아 호버 UI·강조를 갱신하고, 입력 시 상호작용을 실행한다.
    /// 거리 조건은 레이 길이(InteractionSettings.MaxDistance)로 판정한다.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private InteractionSettings settings;
        [Tooltip("Assets/InputSystem_Actions.inputactions")]
        [SerializeField] private InputActionAsset inputActions;
        [Tooltip("레이를 쏠 카메라. 비워두면 자신 또는 자식에서 찾는다")]
        [SerializeField] private Camera viewCamera;
        [SerializeField] private HoverUI hoverUI;
        [Tooltip("비워두면 부모에서 찾는다")]
        [SerializeField] private PlayerHands hands;
        [Tooltip("[C] 설치 미리보기. 비워두면 부모에서 찾는다")]
        [SerializeField] private PlacementPreview placementPreview;

        private PlayerController controller;
        private InputAction interactAction;   // E
        private InputAction specialAction;    // F
        private InputAction placeAction;      // C
        private InputAction inspectAction;    // V
        private InputAction discardAction;    // T
        private InputAction cancelAction;     // Q
        private InputAction swapAction;       // R
        private InputAction clickAction;      // 좌클릭 (Player/Attack)
        private InputAction[] allActions;
        private readonly RaycastHit[] triggerHits = new RaycastHit[16];
        private IInteractable target;
        private bool placing;
        private float lastSeenTime;
        private Collider targetCollider;
        private Vector3 lastHitPoint;
        private string shownKey;
        private string shownDescription;
        private Perishable targetFood;
        private IFoodHolder targetHolder;

        /// <summary>
        /// 대상이 조작을 처리했을 때(버튼 누르기, 문 여닫기 등). 조준했던 콜라이더와 지점, 누른 키를 함께 넘긴다.
        /// </summary>
        public event System.Action<Collider, Vector3, InteractKey> Touched;

        public PlayerHands Hands => hands;
        public IInteractable Target => target;

        /// <summary>화면 중앙 레이가 지금 맞힌 콜라이더. 상호작용 대상이 아니어도 채워진다(타이머 링 표시 등에 사용). 아무것도 안 맞으면 null.</summary>
        public Collider AimedCollider { get; private set; }

        private void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            if (hands == null) hands = GetComponentInParent<PlayerHands>();
            if (placementPreview == null) placementPreview = GetComponentInParent<PlacementPreview>();
            controller = GetComponentInParent<PlayerController>();

            if (settings == null || inputActions == null || viewCamera == null || hands == null)
            {
                Debug.LogError("PlayerInteractor: settings, inputActions, 카메라, PlayerHands 중 비어 있는 항목이 있습니다.", this);
                enabled = false;
                return;
            }

            interactAction = inputActions.FindAction("Player/Interact", true);
            specialAction = inputActions.FindAction("Player/SpecialAction", true);
            placeAction = inputActions.FindAction("Player/Place", true);
            inspectAction = inputActions.FindAction("Player/Inspect", true);
            discardAction = inputActions.FindAction("Player/Discard", true);
            cancelAction = inputActions.FindAction("Player/Cancel", true);
            swapAction = inputActions.FindAction("Player/SwapSlot", true);
            clickAction = inputActions.FindAction("Player/Attack", true);
            allActions = new[] { interactAction, specialAction, placeAction, inspectAction, discardAction, cancelAction, swapAction, clickAction };
        }

        private void OnEnable()
        {
            if (allActions == null) return;
            foreach (var action in allActions) action.Enable();
        }

        private void OnDisable()
        {
            if (allActions != null)
                foreach (var action in allActions) action.Disable();
            StopPlacing();
            SetTarget(null);
            AimedCollider = null;
        }

        private void Update()
        {
            // 연출 중에는 조준 안내도 띄우지 않는다.
            if (controller != null && controller.Frozen)
            {
                SetTarget(null);
                return;
            }

            // 자세히 보는 중에는 조준 안내가 물건을 덮지 않게 대상을 놓는다.
            var found = FindTarget(out Collider foundCollider, out Vector3 foundPoint);
            if (hands.IsInspecting) found = null;
            // 무거운 것을 든 동안에는 교체 자리만 조준한다.
            if (hands.Inventory.IsHeavy && !(found is RefillSlot)) found = null;
            if (found != null)
            {
                lastSeenTime = Time.time;
                targetCollider = foundCollider;
                lastHitPoint = foundPoint;
                SetTarget(found);
            }
            else if (hands.IsInspecting || !ShouldHoldTarget())
            {
                SetTarget(null);
            }

            if (target != null)
            {
                // 설명 문구는 상태에 따라 바뀔 수 있으므로 매 프레임 비교한다.
                RefreshHover();
            }

            if (controller != null && controller.Locked)
            {
                StopPlacing();
                return;
            }

            // 퍼담기·붓기 동작 중에는 어떤 조작도 받지 않는다. 슬롯을 바꾸거나 통을 내려놓으면 동작이 건너뛰어진다.
            if (hands.IsBusy) return;

            // 손이 직접 처리하는 키: 대상이 없어도 동작한다.
            if (swapAction.WasPressedThisFrame()) hands.Swap();
            // [T]는 조준한 대상(쓰레기통)이 먼저 받고, 아니면 던진다.
            if (discardAction.WasPressedThisFrame() && !HandleKey(discardAction, InteractKey.T)) hands.Discard();

            if (placing) return;   // 설치 중에는 다른 키를 받지 않는다. 미리보기 갱신은 LateUpdate.

            // 대상에게 전달하는 키: 한 프레임에 하나만 처리한다.
            if (HandleKey(interactAction, InteractKey.E)) return;
            if (HandleKey(specialAction, InteractKey.F)) return;
            if (HandlePlaceKey()) return;
            if (HandleKey(inspectAction, InteractKey.V)) return;
            HandleKey(clickAction, InteractKey.Click);
        }

        // [C] 꾹 누르는 동안 미리보기(초록=가능, 빨강=불가), 떼면 가능할 때만 설치. [Q]로 취소.
        private bool HandlePlaceKey()
        {
            if (!placeAction.WasPressedThisFrame()) return false;

            // 대상이 [C]에 반응하면(설비 설치 위치 등) 그쪽이 우선한다.
            if (target != null && target.Interact(this, InteractKey.C))
            {
                Touched?.Invoke(targetCollider, lastHitPoint, InteractKey.C);
                lastSeenTime = float.NegativeInfinity;
                SetTarget(null);
                return true;
            }

            if (!hands.HasMainItem) return false;
            placing = true;
            return true;
        }

        private void UpdatePlacing()
        {
            if (!placing) return;

            // 손이 비었거나 시점이 끊기면 취소한다. 메인이 바뀌면 미리보기가 새 물건으로 다시 만들어진다.
            if (!hands.HasMainItem || cancelAction.WasPressedThisFrame())
            {
                StopPlacing();
                return;
            }

            bool canPlace = false;
            RaycastHit hit = default;
            bool aimed = TryAimSurface(out hit);
            if (placementPreview != null)
            {
                if (aimed) canPlace = placementPreview.Show(hands, hands.Inventory.MainSlot, hit.point, hit.normal, settings.RaycastMask);
                else placementPreview.Hide();
            }

            if (placeAction.WasReleasedThisFrame())
            {
                // 미리보기 컴포넌트가 없으면 판정할 수 없으므로 설치하지 않는다.
                if (canPlace) hands.DropAt(hit.point, hit.normal, hit.collider);
                StopPlacing();
            }
        }

        private void StopPlacing()
        {
            placing = false;
            if (placementPreview != null) placementPreview.Hide();
        }

        private bool TryAimSurface(out RaycastHit hit)
        {
            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            return Physics.Raycast(ray, out hit, settings.MaxDistance,
                settings.RaycastMask, QueryTriggerInteraction.Ignore);
        }

        private bool HandleKey(InputAction action, InteractKey key)
        {
            if (!action.WasPressedThisFrame()) return false;

            // 자세히 보는 중이면 [V]는 대상과 상관없이 닫는다.
            if (key == InteractKey.V && hands.IsInspecting)
            {
                hands.EndInspect();
                return true;
            }

            if (hands.HasMainItem && hands.Inventory.MainSlot.View.TryGetComponent(out IHeldUsedFirst first) && first.UseKey == key)
            {
                first.Use(viewCamera.transform);
                return true;
            }

            bool handled = target != null && target.Interact(this, key);
            if (handled && key != InteractKey.V) Touched?.Invoke(targetCollider, lastHitPoint, key);
            if (!handled)
            {
                // 대상이 처리하지 않은 키의 기본 동작.
                if (key == InteractKey.V) handled = hands.BeginInspect();
                // 무거운 것은 [E]로 다시 내려놓는다.
                else if (key == InteractKey.E && hands.Inventory.IsHeavy) handled = PutDown();
                // [F]: 손에 든 포장 뜯기.
                else if (key == InteractKey.F && hands.HasMainItem
                         && hands.Inventory.MainSlot.View.TryGetComponent(out Packaged packaged))
                    handled = packaged.UnwrapInHands(hands);
                // 손에 든 도구(온도계, 무전기) 쓰기. 키는 도구가 정한다.
                else if (hands.HasMainItem
                         && hands.Inventory.MainSlot.View.TryGetComponent(out IHeldUsable tool) && tool.UseKey == key)
                {
                    tool.Use(viewCamera.transform);
                    handled = true;
                }
            }

            if (handled)
            {
                // 상호작용으로 대상의 상태가 바뀌었을 수 있다(예: 집어서 사라짐). 유예 시간 없이 다시 찾는다.
                lastSeenTime = float.NegativeInfinity;
                SetTarget(null);
            }
            return handled;
        }

        // 조준한 윗면에, 마땅치 않으면 발 앞 바닥에 내려놓는다.
        private bool PutDown()
        {
            if (TryAimSurface(out RaycastHit hit) && hit.normal.y > 0.7f) return hands.DropAt(hit.point, hit.normal, hit.collider);
            Vector3 ahead = hands.transform.position + hands.transform.forward * 0.7f + Vector3.up;
            return Physics.Raycast(ahead, Vector3.down, out hit, 2.5f, settings.RaycastMask, QueryTriggerInteraction.Ignore)
                && hands.DropAt(hit.point, hit.normal, hit.collider);
        }

        // 이동·시점 회전이 모두 끝난 뒤의 카메라 기준으로 위치를 잡아야 한 프레임 늦게 따라와 흔들리지 않는다.
        private void LateUpdate()
        {
            // 이동·시점 회전이 끝난 뒤의 카메라 기준으로 조준해야 실행 순서에 따라 조준점이 튀지 않는다.
            UpdatePlacing();
            if (placementPreview != null) placementPreview.ShowHomes(target as IHomePreview, settings.HomePreviewMaterial);

            if (target == null || hoverUI == null) return;
            hoverUI.Follow(viewCamera, GetHoverAnchor());
        }

        // 조준이 가장자리에서 흔들려 잠깐 놓친 경우 유예 시간 동안 기존 대상을 유지한다(깜빡임 방지).
        // 대상이 파괴됐거나 더 이상 상호작용 불가면 바로 놓는다.
        private bool ShouldHoldTarget()
        {
            if (target == null) return false;
            if (target is Object unityObject && unityObject == null) return false;
            if (!target.CanInteract(hands)) return false;
            return Time.time - lastSeenTime < settings.TargetLossGrace;
        }

        private IInteractable FindTarget(out Collider collider, out Vector3 point)
        {
            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            collider = null;
            point = default;
            AimedCollider = null;
            bool solid = Physics.Raycast(ray, out RaycastHit hit, settings.MaxDistance,
                settings.RaycastMask, QueryTriggerInteraction.Ignore);
            var trigger = FindTriggerTarget(ray, solid ? hit.distance : settings.MaxDistance, out collider, out point);
            if (trigger != null)
            {
                AimedCollider = collider;
                return trigger;
            }
            if (!solid) return null;

            AimedCollider = hit.collider;

            var found = hit.collider.GetComponentInParent<IInteractable>();
            if (found == null || !found.CanInteract(hands)) return null;

            collider = hit.collider;
            point = hit.point;
            return found;
        }

        // 막고 있는 콜라이더보다 앞에 있는 조준용 트리거(IAimTrigger) 가운데 지금 조작할 수 있는 가장 가까운 것.
        private IInteractable FindTriggerTarget(Ray ray, float distance, out Collider collider, out Vector3 point)
        {
            collider = null;
            point = default;
            IInteractable nearest = null;
            float best = float.MaxValue;
            int count = Physics.RaycastNonAlloc(ray, triggerHits, distance, settings.RaycastMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = triggerHits[i];
                if (hit.distance >= best || !hit.collider.isTrigger || !hit.collider.TryGetComponent(out IAimTrigger _)) continue;
                if (!hit.collider.TryGetComponent(out IInteractable found) || !found.CanInteract(hands)) continue;
                best = hit.distance;
                nearest = found;
                collider = hit.collider;
                point = hit.point;
            }
            return nearest;
        }

        // 호버 UI를 붙일 월드 좌표. 작은 물체는 윗면 중앙, 큰 물체(카운터 등)는 조준한 지점 위쪽.
        private Vector3 GetHoverAnchor()
        {
            if (targetCollider == null) return lastHitPoint;

            Bounds bounds = targetCollider.bounds;
            if (bounds.size.magnitude > settings.LargeObjectSize)
            {
                // 윗면이 눈높이보다 높으면(냉장고 문 등) 화면 위로 치우치므로 조준한 지점에 붙인다.
                float height = bounds.max.y < viewCamera.transform.position.y ? bounds.max.y : lastHitPoint.y;
                return new Vector3(lastHitPoint.x, height, lastHitPoint.z);
            }

            return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        }

        private void SetTarget(IInteractable next)
        {
            // 파괴된 MonoBehaviour 는 인터페이스 null 검사를 통과하므로 Unity 객체로 확인한다.
            bool targetDestroyed = target is Object unityObject && unityObject == null;
            if (ReferenceEquals(next, target) && !targetDestroyed) return;

            if (!targetDestroyed && target != null && target.Highlight != null)
                target.Highlight.ClearHover();

            target = next;
            FindFood(next as Component);
            shownKey = null;
            shownDescription = null;

            if (target == null)
            {
                if (hoverUI != null) hoverUI.Hide();
                return;
            }

            if (target.Highlight != null)
            {
                target.Highlight.Configure(settings);
                target.Highlight.SetWhite();
            }
        }

        private void FindFood(Component component)
        {
            targetFood = component != null ? component.GetComponent<Perishable>() : null;
            targetHolder = component != null ? component.GetComponentInParent<IFoodHolder>() : null;
        }

        private void RefreshHover()
        {
            if (hoverUI == null) return;

            // 설비 안의 음식은 조준을 유지한 채로도 바뀌므로 매번 넘긴다.
            hoverUI.SetFood(targetHolder != null ? targetHolder.HeldFood : targetFood);

            string key = target.KeyHint;
            string description = target.Description;
            if (key == shownKey && description == shownDescription) return;

            shownKey = key;
            shownDescription = description;
            hoverUI.Show(key, description);
        }
    }
}
