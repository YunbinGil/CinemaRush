using CinemaRush.Character;
using CinemaRush.Data;
using CinemaRush.Interaction;
using UnityEngine;

namespace CinemaRush.Player
{
    /// <summary>
    /// 손에 든 물건에 맞춰 1인칭 팔을 움직인다. 물건 크기로 손 위치를 정하고,
    /// 집을 때는 손 위치를 집은 곳에서 끌어오고 내려놓거나 건넬 때는 그쪽으로 뻗었다가 돌아온다.
    /// 버튼을 누르거나 문을 여닫을 때는 비어 있는 손을 그 지점으로 뻗는다.
    /// </summary>
    [RequireComponent(typeof(PlayerHands), typeof(HandIK))]
    public class PlayerArms : MonoBehaviour
    {
        [SerializeField] private PlayerArmsSettings settings;
        [Tooltip("조작을 알려 주는 상호작용 컴포넌트. 비워두면 자식에서 찾는다")]
        [SerializeField] private PlayerInteractor interactor;
        [Tooltip("머리와 팔을 뺀 1인칭용 몸, 팔. 손을 숨길 때 함께 끈다")]
        [SerializeField] private Renderer[] firstPersonRenderers;

        private PlayerHands hands;
        private HandIK ik;
        private Transform anchor;
        private Animator animator;
        private Transform neck;
        private Vector3 restPosition;

        private GameObject heldView;
        private bool slotsChanged;

        private Vector3 itemCenter;      // 손 위치 기준 물건 중심
        private Vector3 heldLocalPosition;   // 들고 있는 기본 자세. 여기서 벗어나면 손이 따라간다
        private Quaternion heldLocalRotation;
        private float itemHalfWidth;
        private bool twoHanded;
        private Vector3 handOffset;      // 물건이 요구하는 손 이동
        private float rightWeight;
        private float leftWeight;

        private Vector3 reach;           // 손 위치 기준으로 뻗는 방향과 거리
        private float reachTime = 1f;    // 0~1 진행도
        private float reachDuration;
        private bool giving;
        private float drop;              // 큰 물건을 들 때 손을 내리는 거리
        private float targetDrop;

        private Transform touchTarget;   // 누르는 대상. 문처럼 움직이면 손이 따라간다
        private Vector3 touchPoint;      // touchTarget 기준 지점
        private bool touchPending;
        private float touchProgress = 1f;
        private float touchSide;         // 오른손 1, 왼손 -1
        private Transform rightShoulder;
        private Transform leftShoulder;
        private bool touchWithFinger;
        private ITwoHandGrip grips;      // 쓰는 빗자루처럼 두 손이 잡는 자리를 물건이 정한다
        private bool touchPull;          // 왼손으로 당기는 조작. 팔이 닿게 허리 위도 굽힌다
        private bool punching;           // 누르는 대신 주먹을 날린다
        private Transform spine;
        private float bend;              // 허리를 굽힌 각도(도)
        private float pointing;          // 검지를 편 정도. 손을 뻗은 만큼
        private Vector3 lean;            // 팔이 모자란 만큼 상체를 옮기는 값
        private Finger rightIndex;
        private Finger leftIndex;

        /// <summary>검지 한 개. 펴진 자세는 애니메이션이 적용되기 전의 뼈 회전이다.</summary>
        private class Finger
        {
            public Transform Hand;
            public Transform[] Bones;
            public Quaternion[] Straight;
            public Vector3 Tip;          // 손목에서 손끝까지. 손 위치 기준
        }

        private void Awake()
        {
            var rig = GetComponent<Animator>();
            rightIndex = ReadFinger(rig, HumanBodyBones.RightHand, HumanBodyBones.RightIndexProximal,
                HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal);
            leftIndex = ReadFinger(rig, HumanBodyBones.LeftHand, HumanBodyBones.LeftIndexProximal,
                HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal);
        }

        private static Finger ReadFinger(Animator rig, HumanBodyBones hand, params HumanBodyBones[] joints)
        {
            var finger = new Finger
            {
                Hand = rig.GetBoneTransform(hand),
                Bones = new Transform[joints.Length],
                Straight = new Quaternion[joints.Length],
                Tip = Vector3.forward * 0.15f,
            };
            for (int i = 0; i < joints.Length; i++)
            {
                finger.Bones[i] = rig.GetBoneTransform(joints[i]);
                if (finger.Bones[i] == null) return null;
                finger.Straight[i] = finger.Bones[i].localRotation;
            }
            return finger;
        }

        private void Start()
        {
            hands = GetComponent<PlayerHands>();
            ik = GetComponent<HandIK>();
            anchor = hands.HandAnchor;
            animator = GetComponent<Animator>();
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (interactor == null) interactor = GetComponentInChildren<PlayerInteractor>();
            if (settings == null || anchor == null)
            {
                Debug.LogError("PlayerArms: settings나 손 위치가 비어 있습니다.", this);
                enabled = false;
                return;
            }
            restPosition = anchor.localPosition;
            hands.Inventory.Changed += OnSlotsChanged;
            if (interactor != null) interactor.Touched += OnTouched;
            OnSlotsChanged();
        }

        private void OnDestroy()
        {
            if (hands != null) hands.Inventory.Changed -= OnSlotsChanged;
            if (interactor != null) interactor.Touched -= OnTouched;
        }

        private void OnTouched(Collider touched, Vector3 point, InteractKey key)
        {
            if (touched == null) return;
            // 든 물건으로 하는 조작은 그 손이 물건을 따라가므로 따로 뻗지 않는다.
            var action = touched.GetComponentInParent<IHeldItemAction>();
            if (heldView != null && action != null && action.UsesHeldItem(key)) return;
            touchWithFinger = touched.GetComponentInParent<IFingerTouch>() != null;
            touchPull = key == InteractKey.F && touched.GetComponentInParent<ILeftHandPull>() != null;
            punching = key == InteractKey.Click && touched.GetComponentInParent<IPunchTarget>() != null;
            touchTarget = touched.transform;
            touchPoint = touchTarget.InverseTransformPoint(point);
            touchPending = true;
        }

        // 물건이 오간 조작은 받기·건네기가 이미 보여 주므로, 손의 물건이 그대로일 때만 누른다.
        private void UpdateTouch()
        {
            if (touchPending)
            {
                touchPending = false;
                if (hands.Inventory.MainSlot?.View == heldView && !slotsChanged)
                {
                    touchSide = heldView != null || touchPull ? -1f : 1f;
                    touchProgress = 0f;
                }
            }
            if (touchProgress < 1f)
                touchProgress = Mathf.Min(1f, touchProgress + Time.deltaTime / (punching ? settings.PunchTime : settings.TouchTime));
        }

        // 알림은 물건이 옮겨지기 전에 올 수 있어, 처리는 다음 Update에서 한다.
        private void OnSlotsChanged()
        {
            GameObject next = hands.Inventory.MainSlot?.View;
            // 새로 집는 물건은 아직 원래 자리에 있다.
            if (next != null && next != heldView && !next.transform.IsChildOf(anchor))
                StartReach(next.transform.position, give: false);
            slotsChanged = true;
        }

        // 여기서 읽는 뼈 위치는 당기기 전의 애니메이션 자세다. 손 IK는 당긴 몸에서 계산된다.
        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || neck == null || settings == null) return;

            float z = transform.InverseTransformPoint(neck.position).z;
            float bodyPull = Mathf.Max(0f, z - settings.MaxNeckForward);
            animator.bodyPosition -= transform.forward * bodyPull;
            animator.bodyPosition += lean;
        }

        // 든 물건이 멀리 나간 만큼 허리를 굽혀 어깨를 낮춘다. 몸을 통째로 내리면 발이 바닥에 파묻힌다.
        private float ItemBend()
        {
            // 빗자루를 쓰는 동안은 두 손 자리를 물건이 정하므로 굽히지 않는다. 굽히면 팔뚝이 화면을 가린다.
            if (heldView == null || heldView.transform.parent != anchor || grips != null && grips.Gripping) return 0f;
            float away = Vector3.Distance(heldView.transform.position, anchor.TransformPoint(heldLocalPosition));
            return settings.ItemBendDegrees * Mathf.Clamp01(away / settings.ItemBendDistance);
        }

        private void Update()
        {
            UpdateTouch();
            if (slotsChanged) ApplySlots();
            UpdateAnchor();
            UpdateHands();
        }

        private void ApplySlots()
        {
            slotsChanged = false;
            GameObject next = hands.Inventory.MainSlot?.View;
            // 손이 비었으면 물건이 간 곳으로 뻗는다. 사라진 물건(조합·버리기)은 앞으로 내민다.
            if (next == null && heldView != null && !heldView.transform.IsChildOf(anchor))
            {
                Vector3 target = heldView.activeInHierarchy
                    ? heldView.transform.position
                    : anchor.position + anchor.forward * settings.MaxReach;
                StartReach(target, give: true);
            }
            // 손의 물건이 그대로이고 품목만 바뀐 경우(통이 가득 참 등)는 퍼담는 중일 수 있어, 든 자세를 새로 읽지 않는다.
            if (next != null && next != heldView)
            {
                heldLocalPosition = next.transform.localPosition;
                heldLocalRotation = next.transform.localRotation;
            }
            heldView = next;
            targetDrop = 0f;
            if (heldView != null) Measure(heldView);
        }

        private void StartReach(Vector3 worldPoint, bool give)
        {
            Transform parent = anchor.parent;
            Vector3 toPoint = parent.InverseTransformPoint(worldPoint) - HeldPosition;
            reach = Vector3.ClampMagnitude(toPoint, settings.MaxReach);
            giving = give;
            reachTime = 0f;
            reachDuration = give ? settings.GiveTime : settings.ReceiveTime;
        }

        private Vector3 HeldPosition => restPosition + Vector3.down * drop;

        private void UpdateAnchor()
        {
            drop = Mathf.MoveTowards(drop, targetDrop, Time.deltaTime / settings.BlendTime * 0.3f);
            if (reachTime >= 1f)
            {
                anchor.localPosition = HeldPosition;
                return;
            }

            reachTime = Mathf.Min(1f, reachTime + Time.deltaTime / reachDuration);
            float amount = giving
                ? Mathf.Sin(reachTime * Mathf.PI)                  // 갔다가 돌아온다
                : 1f - Mathf.SmoothStep(0f, 1f, reachTime);        // 집은 곳에서 끌어온다
            anchor.localPosition = HeldPosition + reach * amount;
        }

        /// <summary>물건의 메시 경계를 손 위치 기준으로 잰다. 움직이는 중이어도 든 자세에 있는 것처럼 잰다.</summary>
        private void Measure(GameObject view)
        {
            Transform item = view.transform;
            var bounds = new Bounds();
            bool any = false;
            foreach (var r in view.GetComponentsInChildren<MeshRenderer>())
            {
                Bounds local = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 inItem = item.InverseTransformPoint(r.transform.TransformPoint(corner));
                    Vector3 point = heldLocalPosition + heldLocalRotation * Vector3.Scale(item.localScale, inItem);
                    if (any) bounds.Encapsulate(point);
                    else bounds = new Bounds(point, Vector3.zero);
                    any = true;
                }
            }
            itemCenter = bounds.center;
            handOffset = view.TryGetComponent(out IHandOffset shift) ? shift.HandOffset : Vector3.zero;
            targetDrop = Mathf.Max(0f, bounds.max.y - settings.MaxItemTop);
            itemHalfWidth = bounds.extents.x;
            twoHanded = bounds.size.x >= settings.TwoHandWidth;
            grips = view.GetComponent<ITwoHandGrip>();
        }

        // 쥐기 레이어가 오므린 손에서 검지만 다시 편다. 손끝 위치는 다음 프레임의 손목 위치를 정하는 데 쓴다.
        private void LateUpdate()
        {
            // 다리와 골반은 두고 허리 위만 굽힌다. 애니메이터가 매 프레임 뼈를 다시 쓰므로 누적되지 않는다.
            if (bend > 0f && spine != null) spine.rotation = Quaternion.AngleAxis(bend, transform.right) * spine.rotation;

            if (pointing <= 0f || anchor == null) return;
            Finger finger = touchSide > 0f ? rightIndex : leftIndex;
            if (finger == null) return;

            for (int i = 0; i < finger.Bones.Length; i++)
                finger.Bones[i].localRotation = Quaternion.Slerp(finger.Bones[i].localRotation, finger.Straight[i], pointing);

            // 마지막 관절에서 한 마디 더 나간 곳이 손끝이다.
            Vector3 last = finger.Bones[finger.Bones.Length - 1].position;
            Vector3 tip = last + (last - finger.Bones[finger.Bones.Length - 2].position);
            finger.Tip = anchor.InverseTransformVector(tip - finger.Hand.position);
        }

        private void UpdateHands()
        {
            bool visible = anchor.gameObject.activeInHierarchy;
            foreach (var r in firstPersonRenderers)
            {
                if (r != null && r.enabled != visible) r.enabled = visible;
            }

            bool holding = visible && heldView != null;
            bool putting = visible && giving && reachTime < 1f;
            float step = Time.deltaTime / settings.BlendTime;

            bool gripping = holding && grips != null && grips.Gripping;
            rightWeight = Mathf.MoveTowards(rightWeight, holding || putting ? 1f : 0f, step);
            leftWeight = Mathf.MoveTowards(leftWeight, holding && twoHanded || gripping ? 1f : 0f, step);

            ik.Right = gripping ? Grip(1f, rightWeight) : Pose(1f, rightWeight);
            ik.Left = gripping ? Grip(-1f, leftWeight) : Pose(-1f, leftWeight);

            Vector3 previousLean = lean;
            float previousBend = bend;
            pointing = 0f;
            lean = Vector3.zero;
            bend = visible ? ItemBend() : 0f;
            if (visible && touchProgress < 1f && touchTarget != null)
            {
                if (touchSide > 0f) ik.Right = Touch(ik.Right, rightShoulder, 1f, previousLean, previousBend);
                else ik.Left = Touch(ik.Left, leftShoulder, -1f, previousLean, previousBend);
            }

            // 손 IK는 굽히기 전의 몸에서 풀리므로, 굽힌 뒤 제자리에 오도록 목표를 거꾸로 돌려 둔다.
            if (bend <= 0f) return;
            ik.Right = Unbend(ik.Right);
            ik.Left = Unbend(ik.Left);
        }

        private HandIK.Target Unbend(HandIK.Target target)
        {
            Quaternion back = Quaternion.AngleAxis(-bend, transform.right);
            Vector3 pivot = spine.position;
            target.Position = pivot + back * (target.Position - pivot);
            target.ElbowHint = pivot + back * (target.ElbowHint - pivot);
            target.Rotation = back * target.Rotation;
            return target;
        }

        /// <summary>들고 있던 자세에서 누르는 지점까지 갔다가 돌아온다. 팔보다 먼 곳은 그 방향으로만 뻗는다.</summary>
        private HandIK.Target Touch(HandIK.Target from, Transform shoulder, float side, Vector3 previousLean, float previousBend)
        {
            // 잠깐 머물도록 사인 곡선의 꼭대기를 눌러 편다.
            // 주먹은 빨리 나가고 천천히 돌아온다.
            float progress = punching ? Mathf.Sqrt(touchProgress) : touchProgress;
            float amount = Mathf.Clamp01(Mathf.Sin(progress * Mathf.PI) * 1.4f);
            Vector3 point = touchTarget.TransformPoint(touchPoint);
            // 검지로 누를 때는 손목이 아니라 손끝이 지점에 닿아야 한다.
            Finger finger = side > 0f ? rightIndex : leftIndex;
            bool poke = touchWithFinger && finger != null;
            if (poke)
            {
                point -= anchor.TransformVector(finger.Tip);
                pointing = amount;
            }
            if (poke || punching)
            {
                // 어깨 뼈 위치에는 지난 프레임에 숙인 만큼이 이미 들어 있다.
                Vector3 upright = shoulder.position - previousLean;
                Vector3 toWrist = point - upright;
                float shortfall = Mathf.Max(0f, toWrist.magnitude - settings.ArmReach);
                lean = toWrist.normalized * (Mathf.Min(shortfall, punching ? settings.PunchLean : settings.PointLean) * amount);
            }

            Vector3 reachFrom = shoulder.position - previousLean + lean;
            if (touchPull && spine != null)
            {
                // 어깨 뼈 위치에는 지난 프레임에 굽힌 만큼이 이미 들어 있다.
                bend += settings.PullBendDegrees * amount;
                Quaternion turn = Quaternion.AngleAxis(bend - previousBend, transform.right);
                reachFrom = spine.position + turn * (shoulder.position - spine.position);
            }
            point = reachFrom + Vector3.ClampMagnitude(point - reachFrom, settings.ArmReach);

            var mirror = new Vector3(side, 1f, 1f);
            Vector3 euler = punching ? settings.PunchEuler : poke ? settings.PointEuler : settings.HandEuler;
            Quaternion rotation = anchor.rotation * Quaternion.Euler(euler.x, euler.y * side, euler.z * side);
            Vector3 elbow = point + anchor.rotation * Vector3.Scale(settings.ElbowOffset, mirror);
            bool free = from.Weight <= 0f;

            return new HandIK.Target
            {
                Position = free ? point : Vector3.Lerp(from.Position, point, amount),
                Rotation = free ? rotation : Quaternion.Slerp(from.Rotation, rotation, amount),
                ElbowHint = free ? elbow : Vector3.Lerp(from.ElbowHint, elbow, amount),
                Weight = Mathf.Lerp(from.Weight, 1f, amount),
                Grip = Mathf.Lerp(from.Grip, poke || punching ? 1f : 0.4f, amount),
            };
        }

        /// <summary>물건이 정한 자리를 잡는다. 손목은 그 자리에서 평소 손목 간격만큼 떨어진다.</summary>
        private HandIK.Target Grip(float side, float weight)
        {
            var mirror = new Vector3(side, 1f, 1f);
            Vector3 position = grips.GripPoint(side) + anchor.TransformVector(Vector3.Scale(settings.WristOffset, mirror));
            Vector3 euler = settings.HandEuler;
            return new HandIK.Target
            {
                Position = position,
                Rotation = anchor.rotation * Quaternion.Euler(euler.x, euler.y * side, euler.z * side),
                ElbowHint = position + anchor.TransformVector(Vector3.Scale(settings.ElbowOffset, mirror)),
                Weight = weight,
                Grip = 1f,
            };
        }

        /// <param name="side">오른손 1, 왼손 -1.</param>
        private HandIK.Target Pose(float side, float weight)
        {
            if (weight <= 0f) return default;

            var mirror = new Vector3(side, 1f, 1f);
            Vector3 wrist = itemCenter
                + Vector3.right * (side * (itemHalfWidth + settings.PalmPadding))
                + Vector3.Scale(settings.WristOffset, mirror)
                + handOffset;
            Vector3 euler = settings.HandEuler;
            Quaternion rotation = Quaternion.Euler(euler.x, euler.y * side, euler.z * side);

            Vector3 position = anchor.TransformPoint(wrist);
            Quaternion worldRotation = anchor.rotation * rotation;
            Vector3 elbow = anchor.TransformPoint(wrist + Vector3.Scale(settings.ElbowOffset, mirror));

            // 퍼담기·붓기처럼 물건이 혼자 움직이면 손도 같은 만큼 옮기고 돌린다.
            if (heldView != null && heldView.transform.parent == anchor)
            {
                Transform item = heldView.transform;
                Vector3 restPoint = anchor.TransformPoint(heldLocalPosition);
                Quaternion turn = item.rotation * Quaternion.Inverse(anchor.rotation * heldLocalRotation);
                float away = Vector3.Distance(item.position, restPoint);
                position = item.position + turn * (position - restPoint);
                worldRotation = turn * worldRotation;
                // 팔꿈치는 따라 올리지 않고 바깥 아래에 둔다. 올리면 아래팔이 눈앞을 가로지른다.
                elbow += anchor.parent.TransformVector(new Vector3(side, -1f, 0f)) * away;
            }

            return new HandIK.Target
            {
                Position = position,
                Rotation = worldRotation,
                ElbowHint = elbow,
                Weight = weight,
                Grip = heldView != null ? weight : 0f,
            };
        }
    }
}
