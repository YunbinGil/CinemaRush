using CinemaRush.Data;
using CinemaRush.Interaction;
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

        private InputAction interactAction;
        private IInteractable target;
        private float lastSeenTime;
        private Collider targetCollider;
        private Vector3 lastHitPoint;
        private string shownKey;
        private string shownDescription;

        public PlayerHands Hands => hands;
        public IInteractable Target => target;

        private void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            if (hands == null) hands = GetComponentInParent<PlayerHands>();

            if (settings == null || inputActions == null || viewCamera == null || hands == null)
            {
                Debug.LogError("PlayerInteractor: settings, inputActions, 카메라, PlayerHands 중 비어 있는 항목이 있습니다.", this);
                enabled = false;
                return;
            }

            interactAction = inputActions.FindAction("Player/Interact", true);
        }

        private void OnEnable()
        {
            if (interactAction != null) interactAction.Enable();
        }

        private void OnDisable()
        {
            if (interactAction != null) interactAction.Disable();
            SetTarget(null);
        }

        private void Update()
        {
            var found = FindTarget(out Collider foundCollider, out Vector3 foundPoint);
            if (found != null)
            {
                lastSeenTime = Time.time;
                targetCollider = foundCollider;
                lastHitPoint = foundPoint;
                SetTarget(found);
            }
            else if (!ShouldHoldTarget())
            {
                SetTarget(null);
            }

            if (target == null) return;

            // 설명 문구는 상태에 따라 바뀔 수 있으므로 매 프레임 비교한다.
            RefreshHover();

            if (interactAction.WasPressedThisFrame())
                target.Interact(this);
        }

        // 이동·시점 회전이 모두 끝난 뒤의 카메라 기준으로 위치를 잡아야 한 프레임 늦게 따라와 흔들리지 않는다.
        private void LateUpdate()
        {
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
            if (!Physics.Raycast(ray, out RaycastHit hit, settings.MaxDistance,
                    settings.RaycastMask, QueryTriggerInteraction.Ignore))
                return null;

            var found = hit.collider.GetComponentInParent<IInteractable>();
            if (found == null || !found.CanInteract(hands)) return null;

            collider = hit.collider;
            point = hit.point;
            return found;
        }

        // 호버 UI를 붙일 월드 좌표. 작은 물체는 윗면 중앙, 큰 물체(카운터 등)는 조준한 지점 위쪽.
        private Vector3 GetHoverAnchor()
        {
            if (targetCollider == null) return lastHitPoint;

            Bounds bounds = targetCollider.bounds;
            if (bounds.size.magnitude > settings.LargeObjectSize)
                return new Vector3(lastHitPoint.x, bounds.max.y, lastHitPoint.z);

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

        private void RefreshHover()
        {
            if (hoverUI == null) return;

            string key = target.KeyHint;
            string description = target.Description;
            if (key == shownKey && description == shownDescription) return;

            shownKey = key;
            shownDescription = description;
            hoverUI.Show(key, description);
        }
    }
}
