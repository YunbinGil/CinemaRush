using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 1인칭 팔 자세와 건네기·받기 연출 수치. 위치는 손 위치(HandAnchor) 기준, 오른손 값이며 왼손은 좌우를 뒤집어 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerArmsSettings", menuName = "CinemaRush/Player Arms Settings")]
    public class PlayerArmsSettings : ScriptableObject
    {
        [Header("들고 있는 자세")]
        [Tooltip("물건 옆면에서 손목까지 띄우는 거리(m)")]
        [SerializeField, Min(0f)] private float palmPadding = 0.03f;
        [Tooltip("손목 위치를 물건 중심에서 옮기는 값(m). 아래·뒤로 두면 물건을 받쳐 든다")]
        [SerializeField] private Vector3 wristOffset = new Vector3(0f, -0.03f, -0.07f);
        [Tooltip("손 회전(도). 손 위치 기준")]
        [SerializeField] private Vector3 handEuler = new Vector3(8.9f, 340.2f, 248.5f);
        [Tooltip("팔꿈치가 향할 위치(m). 손목 기준")]
        [SerializeField] private Vector3 elbowOffset = new Vector3(0.3f, -0.35f, -0.3f);
        [Tooltip("물건 폭이 이 값(m) 이상이면 두 손으로 든다")]
        [SerializeField, Min(0f)] private float twoHandWidth = 0.3f;
        [Tooltip("물건 윗면이 손 위치보다 이 높이(m)를 넘으면, 넘는 만큼 손을 내려 화면을 덜 가린다")]
        [SerializeField] private float maxItemTop = 0.17f;
        [Tooltip("자세가 바뀌는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float blendTime = 0.15f;

        [Header("몸 위치")]
        [Tooltip("목이 이 지점(플레이어 기준 앞뒤, m)보다 앞으로 나오면 몸을 당긴다. 달릴 때 상체가 카메라를 덮지 않게 한다")]
        [SerializeField] private float maxNeckForward = -0.06f;

        [Header("누르기·여닫기")]
        [Tooltip("손을 뻗어 누르거나 여닫고 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float touchTime = 0.45f;
        [Tooltip("어깨에서 손목까지 뻗을 수 있는 최대 거리(m)")]
        [SerializeField, Min(0.1f)] private float armReach = 0.55f;
        [Tooltip("검지로 화면을 누를 때의 손 회전(도). 손 위치 기준")]
        [SerializeField] private Vector3 pointEuler = new Vector3(8.9f, 340.2f, 248.5f);
        [Tooltip("검지가 닿지 않을 때 상체를 화면 쪽으로 숙이는 최대 거리(m)")]
        [SerializeField, Min(0f)] private float pointLean = 0.25f;
        [Tooltip("선반의 상자를 당길 때 허리 위를 앞으로 굽히는 최대 각도(도)")]
        [SerializeField, Range(0f, 60f)] private float pullBendDegrees = 25f;

        [Header("펀치")]
        [Tooltip("주먹을 뻗었다가 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float punchTime = 0.35f;
        [Tooltip("주먹을 뻗을 때의 손 회전(도). 손 위치 기준")]
        [SerializeField] private Vector3 punchEuler = new Vector3(327f, 336.6f, 12f);
        [Tooltip("때릴 때 상체를 앞으로 내미는 최대 거리(m)")]
        [SerializeField, Min(0f)] private float punchLean = 0.25f;

        [Header("큰 동작")]
        [Tooltip("퍼담기·붓기처럼 물건이 멀리 갈 때 허리를 굽히는 최대 각도(도). 팔이 눈앞을 가로지르지 않게 어깨를 낮춘다")]
        [SerializeField, Range(0f, 60f)] private float itemBendDegrees = 30f;
        [Tooltip("물건이 들고 있던 자리에서 이만큼(m) 멀어지면 다 굽힌다")]
        [SerializeField, Min(0.01f)] private float itemBendDistance = 0.3f;

        [Header("건네기·받기")]
        [Tooltip("받을 때 손을 뻗었다가 가져오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float receiveTime = 0.22f;
        [Tooltip("내려놓거나 건넬 때 손이 갔다가 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float giveTime = 0.35f;
        [Tooltip("평소 손 위치에서 뻗을 수 있는 최대 거리(m)")]
        [SerializeField, Min(0f)] private float maxReach = 0.2f;

        public float PalmPadding => palmPadding;
        public Vector3 WristOffset => wristOffset;
        public Vector3 HandEuler => handEuler;
        public Vector3 ElbowOffset => elbowOffset;
        public float TwoHandWidth => twoHandWidth;
        public float MaxItemTop => maxItemTop;
        public float BlendTime => blendTime;
        public float MaxNeckForward => maxNeckForward;
        public float TouchTime => touchTime;
        public float ArmReach => armReach;
        public Vector3 PointEuler => pointEuler;
        public float PointLean => pointLean;
        public float PullBendDegrees => pullBendDegrees;
        public float PunchTime => punchTime;
        public Vector3 PunchEuler => punchEuler;
        public float PunchLean => punchLean;
        public float ItemBendDegrees => itemBendDegrees;
        public float ItemBendDistance => itemBendDistance;
        public float ReceiveTime => receiveTime;
        public float GiveTime => giveTime;
        public float MaxReach => maxReach;
    }
}
