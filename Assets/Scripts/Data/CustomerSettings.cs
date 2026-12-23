using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>손님 이동과 대기 군중의 수치.</summary>
    [CreateAssetMenu(fileName = "CustomerSettings", menuName = "CinemaRush/Customer Settings")]
    public class CustomerSettings : ScriptableObject
    {
        [Header("이동")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.6f;
        [Tooltip("이 시간(초) 안에 목적지에 못 닿으면 도착한 것으로 친다. 길이 막혀 주문이 멈추지 않게 하는 안전장치")]
        [SerializeField, Min(1f)] private float travelTimeoutSeconds = 20f;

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

        public float WalkSpeed => walkSpeed;
        public float TravelTimeoutSeconds => travelTimeoutSeconds;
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
