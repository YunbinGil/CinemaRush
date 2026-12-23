using System;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.UI;
using UnityEngine;

namespace CinemaRush.Player
{
    /// <summary>
    /// 플레이어가 손에 든 물건을 관리한다. 슬롯 상태는 <see cref="Inventory"/>가 갖고,
    /// 이 클래스는 월드 오브젝트의 부착·분리와 <see cref="ICarryable"/> 알림을 맡는다.
    /// 메인 슬롯 물건만 손에 보이고 서브 슬롯 물건은 숨겨 둔다.
    /// </summary>
    public class PlayerHands : MonoBehaviour
    {
        [Tooltip("물건이 붙는 손 위치. 비워두면 카메라 아래에 자동으로 만든다")]
        [SerializeField] private Transform handAnchor;
        [Tooltip("handAnchor를 자동으로 만들 때 카메라 기준 위치")]
        [SerializeField] private Vector3 defaultHandLocalPosition = new Vector3(0.25f, -0.25f, 0.5f);
        [Tooltip("바닥·작업대에 내려놓을 때 표면에서 띄울 거리(m)")]
        [SerializeField, Min(0f)] private float dropSurfaceOffset = 0f;
        [Header("버리기([T])")]
        [Tooltip("버린 물건이 앞쪽 장애물에 파묻히지 않도록 확보하는 반경(m). 물건 크기보다 약간 크게")]
        [SerializeField, Min(0.01f)] private float discardClearance = 0.2f;
        [Tooltip("버릴 때 장애물로 취급할 레이어")]
        [SerializeField] private LayerMask discardObstacleMask = ~0;
        [Tooltip("던지는 속도(m/s). 보는 방향으로 날아간다")]
        [SerializeField, Min(0f)] private float throwSpeed = 3.5f;
        [Tooltip("던질 때 위로 더해 주는 속도(m/s). 수평으로 던져도 살짝 포물선을 그리게 한다")]
        [SerializeField, Min(0f)] private float throwUpBoost = 1f;
        [Tooltip("버릴 때 주는 회전 속도(rad/s). 축은 무작위")]
        [SerializeField, Min(0f)] private float discardSpin = 4f;

        [Header("HUD")]
        [Tooltip("슬롯 HUD. 씬의 UI Canvas 아래에 둔다")]
        [SerializeField] private HandsHUD hud;

        // 영수증처럼 납작한 면은 표면과 높이가 같으면 지지직거리므로(z-fighting) 최소한 이만큼 띄운다(m).
        private const float MinSurfaceLift = 0.003f;

        private Camera viewCamera;

        public Transform HandAnchor => handAnchor;
        public Inventory Inventory { get; } = new Inventory();

        public bool HasMainItem => Inventory.MainSlot != null;
        public bool CanPickUp => Inventory.HasFreeSlot;

        /// <summary>메인 슬롯 물건을 자세히 보는 중인지. 실제 검사 UI·애니메이션은 이후 이슈에서 이 값을 본다.</summary>
        public bool IsInspecting { get; private set; }
        public event Action<bool> InspectChanged;

        /// <summary>슬롯이 가득 차 더 들 수 없는 상태에서 줍기를 시도했을 때.</summary>
        public event Action HandsBusy;

        public void NotifyBusy() => HandsBusy?.Invoke();

        private void Awake()
        {
            viewCamera = GetComponentInChildren<Camera>();
            if (handAnchor == null)
            {
                var cam = viewCamera;
                var anchorObject = new GameObject("HandAnchor");
                handAnchor = anchorObject.transform;
                handAnchor.SetParent(cam != null ? cam.transform : transform, false);
                handAnchor.localPosition = defaultHandLocalPosition;
            }

            if (hud != null) hud.Bind(this);
            else Debug.LogWarning("PlayerHands: HandsHUD가 비어 있어 슬롯 상태가 화면에 표시되지 않습니다.", this);
        }

        /// <summary>물건을 슬롯에 넣고 손(메인)이나 서브 위치로 옮긴다. 슬롯이 가득 차면 false.</summary>
        public bool TryPickUp(ItemInstance item)
        {
            if (item == null || !Inventory.TryAdd(item)) return false;

            item.View.transform.SetParent(handAnchor, false);
            item.View.transform.localPosition = Vector3.zero;
            item.View.transform.localRotation = Quaternion.identity;
            Notify(item, picked: true);
            RefreshVisibility();
            return true;
        }

        /// <summary>메인 물건을 다른 물건에 써서 없앤다(뚜껑을 컵에 덮는 등).</summary>
        public void ConsumeMain()
        {
            ItemInstance item = Inventory.TakeMain();
            if (item == null) return;

            EndInspect();
            item.View.SetActive(false);
            Destroy(item.View);
        }

        /// <summary>어느 슬롯에 있든 <paramref name="view"/>를 빼낸다. 오브젝트 처리는 호출자가 한다.</summary>
        public bool Remove(GameObject view)
        {
            if (Inventory.MainSlot?.View == view) EndInspect();
            return Inventory.Remove(view);
        }

        /// <summary>메인 물건을 손에서 빼 설비에 넘긴다. 오브젝트의 부모·위치는 받는 쪽이 정한다. 손이 비어 있으면 null.</summary>
        public ItemInstance ReleaseMain()
        {
            if (!HasMainItem) return null;
            EndInspect();
            return Inventory.TakeMain();
        }

        /// <summary>손의 메인 오브젝트는 그대로 두고 품목만 바꾼다.</summary>
        public void ChangeMainData(ItemData data)
        {
            if (!HasMainItem) return;
            EndInspect();
            Inventory.ReplaceMain(new ItemInstance(data, Inventory.MainSlot.View));
        }

        /// <summary>화면을 크게 볼 때처럼 손에 든 물건을 잠시 가린다.</summary>
        public void SetHandsVisible(bool visible) => handAnchor.gameObject.SetActive(visible);

        /// <summary>메인과 서브를 맞바꾼다.</summary>
        public void Swap()
        {
            EndInspect();
            Inventory.Swap();
            RefreshVisibility();
        }

        /// <summary>
        /// 물건을 표면 위 <paramref name="point"/>에 놓을 때의 자세. 물건 바닥이 표면에 닿도록 높이를 맞추고
        /// 방향은 플레이어가 보는 쪽을 따른다. 미리보기와 실제 내려놓기가 같은 값을 쓴다.
        /// </summary>
        public void GetPlacementPose(ItemInstance item, Vector3 point, Vector3 surfaceNormal,
            out Vector3 position, out Quaternion rotation, out Bounds bounds)
        {
            rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Transform view = item.View.transform;
            Vector3 scale = view.lossyScale;

            // 렌더러 경계 상자의 모서리를 물건 로컬 공간으로 옮긴 뒤, 놓을 자세에서의 월드 오프셋으로 환산한다.
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            bool any = false;
            foreach (var r in item.View.GetComponentsInChildren<Renderer>())
            {
                Bounds local = r is MeshRenderer ? r.localBounds : default;
                if (!(r is MeshRenderer)) continue;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 inView = view.InverseTransformPoint(r.transform.TransformPoint(corner));
                    Vector3 offset = rotation * Vector3.Scale(inView, scale);
                    min = Vector3.Min(min, offset);
                    max = Vector3.Max(max, offset);
                    any = true;
                }
            }
            if (!any) { min = max = Vector3.zero; }

            position = point + Vector3.up * (-min.y + Mathf.Max(dropSurfaceOffset, MinSurfaceLift));
            bounds = new Bounds(position + (min + max) * 0.5f, max - min);
        }

        /// <summary>메인 물건을 월드의 지정 위치에 내려놓는다. 손이 비어 있으면 false.</summary>
        public bool DropAt(Vector3 point, Vector3 surfaceNormal, Collider surface = null)
        {
            ItemInstance item = Inventory.MainSlot;
            if (item == null) return false;

            Place(item, point, surfaceNormal);
            // 트레이 위(또는 트레이에 올린 물건 위)에 놓으면 그 트레이가 받는다.
            if (surface != null) surface.GetComponentInParent<IPlacementSurface>()?.Receive(item);
            return true;
        }

        /// <summary>물건을 지정 위치에 놓는다. 손에 든 것이면 손에서 뺀다.</summary>
        public void Place(ItemInstance item, Vector3 point) => Place(item, point, Vector3.up);

        private void Place(ItemInstance item, Vector3 point, Vector3 surfaceNormal)
        {
            // 서브칸의 물건은 꺼져 있어 크기를 잴 수 없으므로 먼저 켠다.
            item.View.SetActive(true);
            GetPlacementPose(item, point, surfaceNormal, out Vector3 position, out Quaternion rotation, out _);
            Remove(item.View);

            Transform view = item.View.transform;
            view.SetParent(null, true);
            view.SetPositionAndRotation(position, rotation);
            Notify(item, picked: false);
            RefreshVisibility();
        }

        /// <summary>
        /// 메인 물건을 보는 방향으로 살짝 던진다. 손 위치에서 나가 포물선을 그리며 떨어지고 회전한다.
        /// 손 앞이 벽·카운터로 막혀 있으면 던지지 않고 그 자리에 떨어뜨린다. 손이 비어 있으면 false.
        /// </summary>
        public bool Discard()
        {
            ItemInstance item = Inventory.Discard();
            if (item == null) return false;

            EndInspect();

            Transform view = item.View.transform;
            Vector3 lookDirection = viewCamera != null ? viewCamera.transform.forward : transform.forward;

            // 눈에서 손까지 사이에 장애물이 있으면 손 위치가 아니라 그 앞에서 시작한다.
            Vector3 eye = viewCamera != null ? viewCamera.transform.position : transform.position + Vector3.up * 1.5f;
            Vector3 toHand = handAnchor.position - eye;
            float handDistance = toHand.magnitude;
            Vector3 toHandDirection = handDistance > 0.001f ? toHand / handDistance : lookDirection;
            float distance = FreeDistance(eye, toHandDirection, handDistance);
            bool blocked = distance < handDistance - 0.001f;

            view.SetParent(null, true);
            view.SetPositionAndRotation(
                eye + toHandDirection * distance,
                Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            item.View.SetActive(true);

            // 물리는 OnDropped 에서 켜지므로 Rigidbody 가 없으면 먼저 붙여 둔다.
            if (!item.View.TryGetComponent(out Rigidbody body))
                body = item.View.AddComponent<Rigidbody>();

            Notify(item, picked: false);

            body.isKinematic = false;
            // 얇은 바닥·판을 빠른 물건이 뚫고 지나가지 않게 한다. 이 방식은 트레이가 다시 kinematic 으로 바꿔도 동작한다.
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.linearVelocity = blocked ? Vector3.zero : lookDirection * throwSpeed + Vector3.up * throwUpBoost;
            body.angularVelocity = UnityEngine.Random.onUnitSphere * discardSpin;

            RefreshVisibility();
            return true;
        }

        /// <summary>
        /// <paramref name="origin"/>에서 <paramref name="direction"/>으로 물건 반경만큼 두께를 두고 쏴서,
        /// 장애물에 닿기 전까지 갈 수 있는 거리를 돌려준다. 플레이어 자신의 콜라이더는 무시한다.
        /// </summary>
        private float FreeDistance(Vector3 origin, Vector3 direction, float maxDistance)
        {
            float free = maxDistance;
            var hits = Physics.SphereCastAll(origin, discardClearance, direction, maxDistance,
                discardObstacleMask, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.collider.GetComponentInParent<PlayerHands>() == this) continue;
                // 이미 겹친 채로 시작한 대상은 distance 가 0 이므로 그 자리에서 멈추게 된다.
                free = Mathf.Min(free, hit.distance);
            }
            return free;
        }

        /// <summary>메인 물건 자세히 보기 시작([V]). 검사할 수 없는 물건이면 false.</summary>
        public bool BeginInspect()
        {
            ItemInstance main = Inventory.MainSlot;
            if (main == null || !main.Data.CanInspect || IsInspecting) return false;

            IsInspecting = true;
            InspectChanged?.Invoke(true);
            return true;
        }

        /// <summary>자세히 보기 종료([V]). 물건을 바꾸거나 내려놓아도 끝난다.</summary>
        public void EndInspect()
        {
            if (!IsInspecting) return;
            IsInspecting = false;
            InspectChanged?.Invoke(false);
        }

        private void RefreshVisibility()
        {
            if (Inventory.MainSlot != null) Inventory.MainSlot.View.SetActive(true);
            if (Inventory.SubSlot != null) Inventory.SubSlot.View.SetActive(false);
        }

        private static void Notify(ItemInstance item, bool picked)
        {
            foreach (var carryable in item.View.GetComponents<ICarryable>())
            {
                if (picked) carryable.OnPicked();
                else carryable.OnDropped();
            }
        }
    }
}
