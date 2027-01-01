using System;
using System.Collections;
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
        [Tooltip("버린 물건이 앞쪽 장애물에 파묻히지 않도록 띄우는 반경의 상한(m). 이보다 작은 물건은 제 크기만큼만 띄운다")]
        [SerializeField, Min(0.01f)] private float discardClearance = 0.2f;
        [Tooltip("버릴 때 장애물로 취급할 레이어")]
        [SerializeField] private LayerMask discardObstacleMask = ~0;
        [Tooltip("던지는 속도(m/s). 보는 방향으로 날아간다")]
        [SerializeField, Min(0f)] private float throwSpeed = 3.5f;
        [Tooltip("던질 때 위로 더해 주는 속도(m/s). 수평으로 던져도 살짝 포물선을 그리게 한다")]
        [SerializeField, Min(0f)] private float throwUpBoost = 1f;
        [Tooltip("버릴 때 주는 회전 속도(rad/s). 축은 무작위")]
        [SerializeField, Min(0f)] private float discardSpin = 4f;
        [Tooltip("손에서 조준선까지 옮겨 가는 시간(초). 이 동안은 충돌하지 않는다. 0이면 조준선에서 바로 날아간다")]
        [SerializeField, Min(0f)] private float throwWindupSeconds = 0.08f;

        [Header("HUD")]
        [Tooltip("슬롯 HUD. 씬의 UI Canvas 아래에 둔다")]
        [SerializeField] private HandsHUD hud;

        // 영수증처럼 납작한 면은 표면과 높이가 같으면 지지직거리므로(z-fighting) 최소한 이만큼 띄운다(m).
        private const float MinSurfaceLift = 0.003f;

        // 제자리에서 이만큼 벗어나야 되찾을 대상으로 본다(m).
        private const float AwayDistance = 0.05f;

        private Camera viewCamera;
        private CharacterController bodyCollider;

        public Transform HandAnchor => handAnchor;
        public Inventory Inventory { get; } = new Inventory();

        public bool HasMainItem => Inventory.MainSlot != null;
        public bool CanPickUp => Inventory.HasFreeSlot;

        /// <summary>손에 든 물건이 동작 중인지(퍼담기, 붓기).</summary>
        public bool IsBusy => HasMainItem && Inventory.MainSlot.View.TryGetComponent(out IHeldBusy held) && held.IsBusy;

        /// <summary>메인 슬롯 물건을 자세히 보는 중인지. 실제 검사 UI·애니메이션은 이후 이슈에서 이 값을 본다.</summary>
        public bool IsInspecting { get; private set; }
        public event Action<bool> InspectChanged;

        /// <summary>슬롯이 가득 차 더 들 수 없는 상태에서 줍기를 시도했을 때.</summary>
        public event Action HandsBusy;

        public void NotifyBusy() => HandsBusy?.Invoke();

        private void Awake()
        {
            viewCamera = GetComponentInChildren<Camera>();
            bodyCollider = GetComponent<CharacterController>();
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
            if (HasMainItem) ChangeData(Inventory.MainSlot.View, data);
        }

        /// <summary>어느 슬롯에 있든 <paramref name="view"/>의 품목만 바꾼다. 들고 있지 않으면 아무것도 하지 않는다.</summary>
        public void ChangeData(GameObject view, ItemData data)
        {
            if (Inventory.MainSlot?.View == view) EndInspect();
            Inventory.Replace(new ItemInstance(data, view));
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
            Bounds shape = ShapeAt(item.View.transform, rotation);
            position = point + Vector3.up * (-shape.min.y + Mathf.Max(dropSurfaceOffset, MinSurfaceLift));
            bounds = new Bounds(position + shape.center, shape.size);
        }

        // 물건을 rotation 자세로 두었을 때 메시가 차지하는 범위. 기준점(pivot)에서 잰 월드 오프셋이다.
        private static Bounds ShapeAt(Transform view, Quaternion rotation)
        {
            Vector3 scale = view.lossyScale;

            // 렌더러 경계 상자의 모서리를 물건 로컬 공간으로 옮긴 뒤, 그 자세에서의 월드 오프셋으로 환산한다.
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            bool any = false;
            foreach (var r in view.GetComponentsInChildren<MeshRenderer>())
            {
                Bounds local = r.localBounds;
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

            var shape = new Bounds();
            shape.SetMinMax(min, max);
            return shape;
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

        /// <summary><paramref name="view"/>가 손(메인·서브)에 없고 <paramref name="home"/>에서도 벗어나 있는지.</summary>
        public bool IsAway(GameObject view, Vector3 home) =>
            Inventory.MainSlot?.View != view && Inventory.SubSlot?.View != view
            && (view.transform.position - home).sqrMagnitude > AwayDistance * AwayDistance;

        /// <summary>
        /// 손에 있든 월드에 있든 <paramref name="view"/>를 제자리로 되돌려 고정한다(거치대, 다음 날 복귀).
        /// </summary>
        public void ReturnTo(GameObject view, Vector3 position, Quaternion rotation)
        {
            if (Inventory.MainSlot?.View == view) Place(Inventory.MainSlot, position);
            else if (Inventory.SubSlot?.View == view) Place(Inventory.SubSlot, position);

            // 던져서 물리가 붙은 물건도 제자리에서는 움직이지 않게 한다.
            if (view.TryGetComponent(out Rigidbody body))
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.isKinematic = true;
            }
            view.transform.SetParent(null, true);
            view.transform.SetPositionAndRotation(position, rotation);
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
        /// 메인 물건을 보는 방향으로 던진다. 손이 아니라 조준선(화면 가운데) 위에서 날아가므로 조준선에 걸리는 것에만
        /// 막히고, 화면에서는 손에서 조준선으로 짧게 옮겨 간 뒤 포물선을 그린다.
        /// 조준선 바로 앞이 벽·카운터로 막혀 있으면 던지지 않고 그 앞에 떨어뜨린다. 손이 비어 있으면 false.
        /// </summary>
        public bool Discard()
        {
            if (Inventory.IsHeavy) return false;
            ItemInstance item = Inventory.Discard();
            if (item == null) return false;

            EndInspect();
            Throw(item);
            return true;
        }

        /// <summary>손에 없는 물건을 손 위치에서 꺼내 버리기와 똑같이 던진다(디버그 아이템 스폰). 손 슬롯은 건드리지 않는다.</summary>
        public void ThrowNew(ItemInstance item)
        {
            item.View.transform.position = handAnchor.position;
            Throw(item);
        }

        private void Throw(ItemInstance item)
        {
            Transform view = item.View.transform;
            item.View.SetActive(true);
            Vector3 lookDirection = viewCamera != null ? viewCamera.transform.forward : transform.forward;
            Vector3 eye = viewCamera != null ? viewCamera.transform.position : transform.position + Vector3.up * 1.5f;

            Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Bounds shape = ShapeAt(view, rotation);
            float radius = Mathf.Min(discardClearance, Mathf.Max(shape.extents.x, shape.extents.z));

            // 물건 가운데가 놓일 자리: 조준선 위에서 손만큼 앞. 아래를 보면 조준선이 몸을 지나므로 몸 앞으로 민다.
            Vector3 center = eye + lookDirection * Mathf.Max(0f, Vector3.Dot(handAnchor.position - eye, lookDirection));
            float bodyEdge = (bodyCollider != null ? bodyCollider.radius : 0f) + radius;
            float ahead = Vector3.Dot(center - transform.position, transform.forward);
            if (ahead < bodyEdge) center += transform.forward * (bodyEdge - ahead);

            // 눈에서 그 자리까지 가려져 있으면 장애물 앞에서 떨어뜨린다.
            Vector3 toCenter = center - eye;
            float length = toCenter.magnitude;
            Vector3 aim = length > 0.001f ? toCenter / length : lookDirection;
            float free = FreeDistance(eye, aim, length + radius);
            bool blocked = free < length + radius - 0.001f;
            if (blocked) center = eye + aim * Mathf.Max(0f, free - radius);

            view.SetParent(null, true);

            // 물리는 OnDropped 에서 켜지므로 Rigidbody 가 없으면 먼저 붙여 둔다.
            if (!item.View.TryGetComponent(out Rigidbody body))
                body = item.View.AddComponent<Rigidbody>();

            Notify(item, picked: false);

            // 조준선까지 옮기는 동안은 물리를 멈추고 충돌을 끈다.
            body.isKinematic = true;
            body.detectCollisions = false;
            // 얇은 바닥·판을 빠른 물건이 뚫고 지나가지 않게 한다. 이 방식은 트레이가 다시 kinematic 으로 바꿔도 동작한다.
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            Vector3 velocity = blocked ? Vector3.zero : lookDirection * throwSpeed + Vector3.up * throwUpBoost;
            StartCoroutine(Launch(view, body, center - shape.center, rotation, velocity));

            RefreshVisibility();
        }

        // 손에 있던 자리에서 조준선의 출발점까지 옮긴 뒤 물리에 맡긴다. 옮기는 동안에는 손 옆의 물체에 걸리지 않는다.
        private IEnumerator Launch(Transform view, Rigidbody body, Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            Vector3 fromPosition = view.position;
            Quaternion fromRotation = view.rotation;
            for (float time = Time.deltaTime; time < throwWindupSeconds; time += Time.deltaTime)
            {
                float t = time / throwWindupSeconds;
                view.SetPositionAndRotation(Vector3.Lerp(fromPosition, position, t),
                    Quaternion.Slerp(fromRotation, rotation, t));
                yield return null;
                if (view == null) yield break;
                // 그 사이 다시 집었으면(부모가 생김) 충돌만 되돌리고 손대지 않는다.
                if (view.parent != null)
                {
                    body.detectCollisions = true;
                    yield break;
                }
            }

            view.SetPositionAndRotation(position, rotation);
            body.detectCollisions = true;
            body.isKinematic = false;
            body.linearVelocity = velocity;
            body.angularVelocity = UnityEngine.Random.onUnitSphere * discardSpin;
        }

        // origin에서 direction으로 레이를 쏴 장애물에 닿기 전까지의 거리를 돌려준다. 플레이어 자신의 콜라이더는 무시한다.
        private float FreeDistance(Vector3 origin, Vector3 direction, float maxDistance)
        {
            float free = maxDistance;
            var hits = Physics.RaycastAll(origin, direction, maxDistance,
                discardObstacleMask, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.collider.GetComponentInParent<PlayerHands>() == this) continue;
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
