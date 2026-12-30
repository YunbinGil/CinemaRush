using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>손님 이동과 대기 군중의 수치.</summary>
    [CreateAssetMenu(fileName = "CustomerSettings", menuName = "CinemaRush/Customer Settings")]
    public class CustomerSettings : ScriptableObject
    {
        [Header("이동")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.6f;
        [Tooltip("맞고 도망갈 때의 속도")]
        [SerializeField, Min(0.1f)] private float fleeSpeed = 5f;
        [Tooltip("이 시간(초) 안에 목적지에 못 닿으면 도착한 것으로 친다. 길이 막혀 주문이 멈추지 않게 하는 안전장치")]
        [SerializeField, Min(1f)] private float travelTimeoutSeconds = 20f;
        [Tooltip("나가는 손님은 출구에서 이 거리(m) 안에 들면 나간 것으로 친다. 한 점에 몰려 서로 막지 않게")]
        [SerializeField, Min(0f)] private float exitRadius = 2f;

        [Header("대기 군중")]
        [Tooltip("대기하는 손님끼리의 최소 거리(m)")]
        [SerializeField, Min(0.2f)] private float spacing = 0.9f;
        [Tooltip("새 손님이 이미 있는 무리에 끼는 확률")]
        [SerializeField, Range(0f, 1f)] private float joinChance = 0.6f;
        [SerializeField, Min(1)] private int maxGroupSize = 4;
        [Tooltip("서로 다른 무리 사이의 최소 거리(m). 춤처럼 자리를 차지하는 동작이 나올 여유가 된다")]
        [SerializeField, Min(0.2f)] private float groupGap = 1.7f;
        [Tooltip("새 무리가 픽업대에서 멀어질 수 있는 정도(m). 0이면 항상 가까운 곳부터 채운다")]
        [SerializeField, Min(0f)] private float scatter = 2.5f;
        [Tooltip("무리에 있는 손님이 카운터 대신 일행을 보는 확률")]
        [SerializeField, Range(0f, 1f)] private float chatChance = 0.6f;

        [Header("대기 중 시선")]
        [Tooltip("카운터에서 바라보는 지점을 흩는 폭(m)")]
        [SerializeField, Min(0f)] private float lookWidth = 3f;
        [Tooltip("그 방향에서 좌우로 더 틀어지는 최대 각도")]
        [SerializeField, Range(0f, 180f)] private float lookAngle = 35f;
        [Tooltip("방향을 다시 바꾸기까지(초). 최소·최대")]
        [SerializeField] private Vector2 lookInterval = new Vector2(3f, 9f);
        [Tooltip("대기 중 몸을 돌리는 속도(도/초)")]
        [SerializeField, Min(1f)] private float lookTurnSpeed = 90f;

        [Header("난동 구경")]
        [Tooltip("이 거리(m) 안에서 난동이 벌어지면 가끔 쳐다본다")]
        [SerializeField, Min(0f)] private float gawkDistance = 9f;
        [Tooltip("난동이 시작되고 처음 돌아보기까지 최대 시간(초). 손님마다 다르다")]
        [SerializeField, Min(0f)] private float gawkReactionSeconds = 1.5f;
        [Tooltip("한 번 쳐다보는 시간(초). 최소·최대")]
        [SerializeField] private Vector2 gawkSeconds = new Vector2(1.2f, 3f);
        [Tooltip("다시 쳐다보기까지(초). 최소·최대")]
        [SerializeField] private Vector2 gawkPause = new Vector2(1.5f, 5f);
        [Tooltip("대기 손님이 방향을 바꿀 때 난동 쪽으로 몸을 돌리는 확률")]
        [SerializeField, Range(0f, 1f)] private float gawkTurnChance = 0.5f;

        public float GawkDistance => gawkDistance;
        public float GawkTurnChance => gawkTurnChance;
        public float NextGawkReaction() => Random.Range(0f, gawkReactionSeconds);
        public float NextGawkSeconds() => Random.Range(gawkSeconds.x, gawkSeconds.y);
        public float NextGawkPause() => Random.Range(gawkPause.x, gawkPause.y);

        [Header("목격")]
        [Tooltip("무엇을 보았는지 판정할 때의 눈높이(m)")]
        [SerializeField, Min(0f)] private float eyeHeight = 1.5f;

        public float WalkSpeed => walkSpeed;
        public float FleeSpeed => fleeSpeed;
        public float EyeHeight => eyeHeight;
        public float TravelTimeoutSeconds => travelTimeoutSeconds;
        public float ExitRadius => exitRadius;
        public float Spacing => spacing;
        public float JoinChance => joinChance;
        public int MaxGroupSize => maxGroupSize;
        public float GroupGap => groupGap;
        public float Scatter => scatter;
        public float ChatChance => chatChance;
        public float LookWidth => lookWidth;
        public float LookAngle => lookAngle;
        public float LookTurnSpeed => lookTurnSpeed;
        public float NextLookInterval() => Random.Range(lookInterval.x, lookInterval.y);
    }
}
