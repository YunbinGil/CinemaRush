using UnityEngine;

namespace CinemaRush.Customers
{
    /// <summary>
    /// 앉은 손님의 두 손을 팔걸이에 올린다. 클립이 뼈를 잡은 뒤(LateUpdate) 팔만 두 관절 IK로 다시 맞춘다.
    /// 손님은 Animator Controller 없이 Playables로 재생하므로 OnAnimatorIK를 쓸 수 없다.
    /// </summary>
    public class SeatedArms : MonoBehaviour
    {
        private struct Arm
        {
            public Transform Upper, Lower, Hand, Finger, Thumb;
            // -1은 왼팔, 1은 오른팔.
            public float Side;
            public Vector3 Target;
        }

        [SerializeField] private Animator animator;
        [Header("물건 내밀기(머리 기준, m)")]
        [Tooltip("팔꿈치가 굽도록 팔 길이보다 가깝고 낮게 둔다")]
        [SerializeField] private float offerForward = 0.34f;
        [SerializeField] private float offerDrop = 0.42f;
        [SerializeField] private float offerSide = 0.08f;
        [Tooltip("손목에서 물건 중심까지 앞·위로. 위로 편 손바닥에 올려 둔다")]
        [SerializeField] private float offerReach = 0.1f;
        [SerializeField] private float offerLift = 0.06f;
        [Tooltip("물건 윗부분을 뒤로 눕히는 각도. 선 사람이 내려다보기 좋게")]
        [SerializeField] private float offerTilt = 20f;

        private Transform offered;   // 오른손으로 내밀고 있는 물건
        private bool cup;            // 컵이면 손에 쥔다. 아니면 손 위에 얹어 내민다
        private Vector3 cupCenter;   // 컵 가운데(컵 기준)
        private float cupRadius;
        private bool rightOnly;
        private Vector3 offerSpot;   // 내민 손의 자리(손님 기준). 걸어도 함께 움직인다.

        private Arm left;
        private Arm right;
        private float weight;
        private float goal;
        private float speed;

        /// <summary><paramref name="seconds"/> 동안 손을 주어진 손목 위치로 옮긴다.</summary>
        public void Rest(Vector3 leftWrist, Vector3 rightWrist, float seconds)
        {
            if (left.Upper == null) Collect();
            rightOnly = false;
            left.Target = leftWrist;
            right.Target = rightWrist;
            goal = 1f;
            speed = 1f / seconds;
            enabled = true;
        }

        /// <summary>오른손으로 <paramref name="item"/>을 앞으로 내민다. 물건의 앞면(-Z)은 마주 선 사람을 본다.</summary>
        public void Offer(Transform item, float seconds, float lower = 0f, bool cup = false)
        {
            if (left.Upper == null) Collect();
            offered = item;
            RelaxFingers();
            this.cup = cup;
            if (cup) MeasureCup(item);
            rightOnly = true;
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            offerSpot = transform.InverseTransformPoint(head.position + Vector3.down * (offerDrop + lower)
                + transform.forward * offerForward + transform.right * offerSide);
            right.Target = transform.TransformPoint(offerSpot);
            goal = 1f;
            speed = 1f / seconds;
            enabled = true;
            Carry();
        }

        // 컵의 원점이 어디든 가운데를 쥐도록 모양에서 잰다.
        private void MeasureCup(Transform item)
        {
            var parts = item.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) return;

            Bounds bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            cupCenter = item.InverseTransformPoint(bounds.center);
            // 뚜껑이 몸통보다 넓다.
            cupRadius = Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.85f;
        }

        // 손가락 마디를 컵 둘레로 감는다. 검지·나머지 손가락은 앞쪽, 엄지는 몸 쪽을 돌아간다.
        private static readonly float[] FingerCurl = { 30f, 75f, 120f };
        private static readonly float[] ThumbCurl = { 65f, 90f, 120f };

        private Transform index;
        private Transform[] fingers;       // 손가락, 검지, 엄지 순으로 셋씩
        private Quaternion[] relaxed;

        private void CollectFingers()
        {
            index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var roots = new[] { right.Finger, index, right.Thumb };
            fingers = new Transform[roots.Length * 3];
            relaxed = new Quaternion[fingers.Length];
            for (int f = 0; f < roots.Length; f++)
            {
                Transform joint = roots[f];
                for (int j = 0; j < 3 && joint != null; j++)
                {
                    fingers[f * 3 + j] = joint;
                    relaxed[f * 3 + j] = joint.localRotation;
                    joint = joint.childCount > 0 ? joint.GetChild(0) : null;
                }
            }
        }

        private void CurlFingers()
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                Transform joint = fingers[i];
                if (joint == null || joint.childCount == 0) continue;

                float angle = (i >= 6 ? ThumbCurl : FingerCurl)[i % 3];
                Vector3 direction = Quaternion.AngleAxis(-angle, transform.up) * transform.forward;
                Aim(joint, joint.GetChild(0).position, joint.position + direction);
            }
        }

        // 클립이 손가락을 움직이지 않으면 감긴 채 남으므로 되돌린다.
        private void RelaxFingers()
        {
            if (fingers == null) return;
            for (int i = 0; i < fingers.Length; i++)
                if (fingers[i] != null) fingers[i].localRotation = relaxed[i];
        }

        private void Carry()
        {
            if (offered == null) return;
            if (cup && right.Finger != null)
            {
                // 컵은 손바닥에 옆면을 대고 똑바로 세워 쥔다.
                if (fingers == null) CollectFingers();
                Vector3 knuckles = index != null ? (right.Finger.position + index.position) * 0.5f : right.Finger.position;
                Vector3 center = right.Hand.position + transform.forward * 0.07f - transform.right * (cupRadius + 0.012f);
                center.y = knuckles.y;
                Quaternion upright = Quaternion.LookRotation(-transform.forward);
                offered.SetPositionAndRotation(center - upright * cupCenter, upright);
                CurlFingers();
                return;
            }
            offered.SetPositionAndRotation(right.Hand.position + transform.forward * offerReach + Vector3.up * offerLift,
                Quaternion.LookRotation(-transform.forward) * Quaternion.Euler(-offerTilt, 0f, 0f));
        }

        /// <summary>손을 클립의 자세로 돌려놓는다.</summary>
        public void Release(float seconds)
        {
            offered = null;
            RelaxFingers();
            goal = 0f;
            speed = 1f / seconds;
        }

        public void Clear()
        {
            RelaxFingers();
            weight = goal = 0f;
            offered = null;
            enabled = false;
        }

        private void Collect()
        {
            left = new Arm
            {
                Side = -1f,
                Upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm),
                Lower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm),
                Hand = animator.GetBoneTransform(HumanBodyBones.LeftHand),
                Finger = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal),
                Thumb = animator.GetBoneTransform(HumanBodyBones.LeftThumbProximal),
            };
            right = new Arm
            {
                Side = 1f,
                Upper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm),
                Lower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm),
                Hand = animator.GetBoneTransform(HumanBodyBones.RightHand),
                Finger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal),
                Thumb = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal),
            };
        }

        private void LateUpdate()
        {
            weight = Mathf.MoveTowards(weight, goal, speed * Time.deltaTime);
            if (weight <= 0f)
            {
                if (goal <= 0f) enabled = false;
                return;
            }
            if (rightOnly && goal > 0f) right.Target = transform.TransformPoint(offerSpot);
            Apply(weight);
            Carry();
        }

        /// <summary>지금 자세 위에 팔 IK를 <paramref name="amount"/>(0~1)만큼 얹는다.</summary>
        public void Apply(float amount)
        {
            if (!rightOnly) Solve(left, amount);
            Solve(right, amount);
        }

        private void Solve(in Arm arm, float amount)
        {
            Vector3 shoulder = arm.Upper.position;
            Vector3 wrist = Vector3.Lerp(arm.Hand.position, arm.Target, amount);
            float upper = Vector3.Distance(shoulder, arm.Lower.position);
            float lower = Vector3.Distance(arm.Lower.position, arm.Hand.position);

            Vector3 toWrist = wrist - shoulder;
            float reach = Mathf.Clamp(toWrist.magnitude, Mathf.Abs(upper - lower) + 0.001f, upper + lower - 0.001f);
            Vector3 direction = toWrist.normalized;
            float cos = Mathf.Clamp((upper * upper + reach * reach - lower * lower) / (2f * upper * reach), -1f, 1f);

            // 팔꿈치는 뒤·바깥으로 뺀다. 물건을 내밀 때는 겨드랑이를 붙이고 아래로 내린다.
            Vector3 pole = rightOnly
                ? transform.right * (arm.Side * 0.2f) - transform.forward * 0.4f - transform.up
                : transform.right * (arm.Side * 0.5f) - transform.forward - transform.up * 0.3f;
            pole = Vector3.ProjectOnPlane(pole, direction).normalized;
            Vector3 elbow = shoulder + direction * (cos * upper) + pole * (Mathf.Sqrt(1f - cos * cos) * upper);

            Aim(arm.Upper, arm.Lower.position, Vector3.Lerp(arm.Lower.position, elbow, amount));
            Aim(arm.Lower, arm.Hand.position, wrist);
            Flatten(arm, amount);
        }

        // 손가락은 앞으로. 엄지를 몸 안쪽에 두면 손바닥이 팔걸이를 덮고, 바깥에 두면 위를 본다(건네기).
        private void Flatten(in Arm arm, float amount)
        {
            if (arm.Finger == null || arm.Thumb == null) return;

            Quaternion before = arm.Hand.rotation;
            Aim(arm.Hand, arm.Finger.position, arm.Hand.position + transform.forward);

            Vector3 axis = (arm.Finger.position - arm.Hand.position).normalized;
            Vector3 thumb = Vector3.ProjectOnPlane(arm.Thumb.position - arm.Hand.position, axis);
            Vector3 inward = Vector3.ProjectOnPlane((rightOnly ? arm.Side : -arm.Side) * transform.right, axis);
            // 컵을 쥘 때는 엄지를 위로 두어 손바닥이 컵 옆면을 향한다.
            if (rightOnly && cup) inward = Vector3.ProjectOnPlane(Vector3.up, axis);
            arm.Hand.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(thumb, inward, axis), axis) * arm.Hand.rotation;
            arm.Hand.rotation = Quaternion.Slerp(before, arm.Hand.rotation, amount);
        }

        private static void Aim(Transform bone, Vector3 from, Vector3 to) =>
            bone.rotation = Quaternion.FromToRotation(from - bone.position, to - bone.position) * bone.rotation;
    }
}
