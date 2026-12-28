using UnityEngine;

namespace CinemaRush.Customers
{
    /// <summary>
    /// 드러누운 자세 위에 오른팔은 플레이어를 향한 삿대질로, 고개는 플레이어를 보게, 다리는 뻗어 발목을 꼬게 덮어쓴다.
    /// 클립이 뼈를 잡은 뒤(LateUpdate) 맞춘다. 프리팹의 T자세를 기준으로 계산하므로 클립의 손·다리 모양에 영향받지 않는다.
    /// </summary>
    public class SprawlPose : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("팔을 들거나 내리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float blendSeconds = 0.4f;
        [Tooltip("팔꿈치를 상대 방향에서 위로 들어 올리는 각도(도). 누운 몸을 팔이 뚫지 않을 만큼 든다")]
        [SerializeField, Range(0f, 90f)] private float elbowLift = 55f;
        [Tooltip("든 팔꿈치를 배 쪽으로 기울이는 각도(도). 팔이 얼굴을 가리지 않게 한다")]
        [SerializeField, Range(0f, 90f)] private float elbowLean = 35f;
        [Tooltip("삿대질로 흔드는 폭(도)")]
        [SerializeField, Range(0f, 45f)] private float jabDegrees = 14f;
        [Tooltip("1초에 흔드는 횟수")]
        [SerializeField, Min(0f)] private float jabsPerSecond = 2.5f;
        [Tooltip("흔들다 멈추기를 되풀이하는 주기(초)")]
        [SerializeField, Min(0.1f)] private float burstSeconds = 2.4f;
        [Tooltip("고개를 돌릴 수 있는 최대 각도(도)")]
        [SerializeField, Range(0f, 90f)] private float headTurnLimit = 70f;

        private static readonly HumanBodyBones[] IndexBones =
        {
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
        };

        private static readonly HumanBodyBones[] ThumbBones =
        {
            HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal,
        };

        // 손가락마다 첫째, 둘째, 셋째 마디 순서.
        private static readonly HumanBodyBones[] CurledBones =
        {
            HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
            HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal,
        };

        // 편 손가락에서 손바닥 쪽으로 접힌 각도(마디 순서).
        private static readonly float[] CurlDegrees = { 75f, 160f, 215f };
        private const float ThumbFold = 40f;

        // 누운 몸에서 다리를 곧게 뻗은 방향을 기준으로 (들어 올림, 안쪽으로 모음) 각도. 오른발이 왼발 위로 넘어간다.
        private static readonly Vector2 RightThigh = new Vector2(14f, 19f);
        private static readonly Vector2 RightShin = new Vector2(4f, 23f);
        private static readonly Vector2 LeftLeg = new Vector2(-2f, 10f);
        // 발끝을 앞으로 늘어뜨리는 각도.
        private const float FootDrop = 25f;

        // 뼈와, T자세에서 모델 기준 회전.
        private struct Bone
        {
            public Transform Transform;
            public Quaternion Rest;
        }

        private Bone upper;
        private Bone lower;
        private Bone hand;
        private Transform neck;
        private Transform hips;
        private Bone rightThigh;
        private Bone rightShin;
        private Bone rightFoot;
        private Bone leftThigh;
        private Bone leftShin;
        private Bone leftFoot;
        private HeadTurn headTurn;
        private Bone[] index;
        private Bone[] thumb;
        private Bone[] curled;
        private Transform target;
        private float weight;
        private bool pointing;
        private float time;

        // 아직 아무 클립도 재생하지 않아 뼈가 프리팹의 T자세에 있을 때 적어 둔다.
        private void Awake()
        {
            upper = Collect(HumanBodyBones.RightUpperArm);
            lower = Collect(HumanBodyBones.RightLowerArm);
            hand = Collect(HumanBodyBones.RightHand);
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            rightThigh = Collect(HumanBodyBones.RightUpperLeg);
            rightShin = Collect(HumanBodyBones.RightLowerLeg);
            rightFoot = Collect(HumanBodyBones.RightFoot);
            leftThigh = Collect(HumanBodyBones.LeftUpperLeg);
            leftShin = Collect(HumanBodyBones.LeftLowerLeg);
            leftFoot = Collect(HumanBodyBones.LeftFoot);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            headTurn = new HeadTurn(animator);
            index = Collect(IndexBones);
            thumb = Collect(ThumbBones);
            curled = Collect(CurledBones);
        }

        public void Point()
        {
            if (target == null && Camera.main != null) target = Camera.main.transform;
            pointing = target != null;
            time = 0f;
            enabled = true;
        }

        /// <summary>팔과 고개를 클립의 자세로 돌려놓는다.</summary>
        public void Release() => pointing = false;

        public void Clear()
        {
            pointing = false;
            weight = 0f;
            enabled = false;
        }

        private Bone[] Collect(HumanBodyBones[] bones) => System.Array.ConvertAll(bones, Collect);

        private Bone Collect(HumanBodyBones bone)
        {
            var found = animator.GetBoneTransform(bone);
            return new Bone
            {
                Transform = found,
                Rest = found == null ? Quaternion.identity : Quaternion.Inverse(animator.transform.rotation) * found.rotation,
            };
        }

        private void LateUpdate()
        {
            weight = Mathf.MoveTowards(weight, pointing ? 1f : 0f, Time.deltaTime / blendSeconds);
            if (weight <= 0f)
            {
                if (!pointing) enabled = false;
                return;
            }

            time += Time.deltaTime;
            float burst = Mathf.Clamp01(Mathf.Sin(time / burstSeconds * 2f * Mathf.PI) * 3f + 1f);
            float jab = Mathf.Sin(time * jabsPerSecond * 2f * Mathf.PI) * jabDegrees * burst;
            float amount = Mathf.SmoothStep(0f, 1f, weight);
            headTurn.Apply(target.position, headTurnLimit, amount);
            PoseArm(amount, jab);
            PoseLegs(amount);
        }

        private void PoseLegs(float amount)
        {
            // 등을 대고 누운 몸: 정수리는 목 쪽, 배는 위를 본다.
            Vector3 headward = Vector3.ProjectOnPlane(neck.position - hips.position, Vector3.up).normalized;
            Quaternion body = Quaternion.LookRotation(Vector3.up, headward);

            Set(rightThigh, body * Leg(RightThigh, -1f), amount);
            Set(rightShin, body * Leg(RightShin, -1f), amount);
            Set(rightFoot, body * Leg(RightShin, -1f) * Quaternion.Euler(FootDrop, 0f, 0f), amount);
            Set(leftThigh, body * Leg(LeftLeg, 1f), amount);
            Set(leftShin, body * Leg(LeftLeg, 1f), amount);
            Set(leftFoot, body * Leg(LeftLeg, 1f) * Quaternion.Euler(FootDrop, 0f, 0f), amount);
        }

        private static Quaternion Leg(Vector2 degrees, float inward) =>
            Quaternion.Euler(0f, 0f, degrees.y * inward) * Quaternion.Euler(-degrees.x, 0f, 0f);

        private void PoseArm(float amount, float jab)
        {
            Vector3 aim = (target.position - upper.Transform.position).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, aim).normalized;

            // 팔꿈치를 가슴 위로 세우고, 거기서 아래팔을 상대에게 뻗는다.
            Vector3 elbow = Vector3.RotateTowards(Quaternion.AngleAxis(-elbowLift, side) * aim,
                (hips.position - neck.position).normalized, elbowLean * Mathf.Deg2Rad, 0f);
            Set(upper, Frame(elbow, Vector3.ProjectOnPlane(side, elbow).normalized), amount);
            Vector3 finger = Quaternion.AngleAxis(jab, side) * (target.position - lower.Transform.position).normalized;
            Set(lower, Frame(finger, side), amount);
            Quaternion palm = Frame(finger, side);
            Set(hand, palm, amount);
            foreach (var bone in index) Set(bone, palm, amount);
            foreach (var bone in thumb) Set(bone, palm * Quaternion.AngleAxis(ThumbFold, Vector3.up), amount);
            for (int i = 0; i < curled.Length; i++)
                Set(curled[i], palm * Quaternion.AngleAxis(-CurlDegrees[i % CurlDegrees.Length], Vector3.forward), amount);
        }

        // T자세의 오른팔은 +X로 뻗고 엄지는 +Z, 손바닥은 -Y를 본다.
        // 이를 direction으로 뻗고 엄지가 위, 손바닥이 왼쪽을 보게 돌리는 회전.
        private static Quaternion Frame(Vector3 direction, Vector3 side) =>
            Quaternion.LookRotation(Vector3.Cross(direction, side), side);

        private static void Set(in Bone bone, Quaternion turn, float amount)
        {
            if (bone.Transform == null) return;
            bone.Transform.rotation = Quaternion.Slerp(bone.Transform.rotation, turn * bone.Rest, amount);
        }
    }
}
