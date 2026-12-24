using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>상영관 입장 시간표와 줄·착석 수치. 시간은 게임 분이고, 상영 시작 시각 기준이다.</summary>
    [CreateAssetMenu(fileName = "EntrySettings", menuName = "CinemaRush/Entry Settings")]
    public class EntrySettings : ScriptableObject
    {
        [Header("임시 시간표 (#18에서 상영 세션으로 옮긴다)")]
        [Tooltip("상영 시작 시각(시). 이른 것부터")]
        [SerializeField] private float[] showStartHours = { 10f, 13f, 16f, 19f };
        [SerializeField] private Vector2Int customersPerShow = new Vector2Int(8, 12);

        [Header("입장 시각 (상영 시작 기준, 게임 분)")]
        [Tooltip("손님이 오기 시작하는 때")]
        [SerializeField, Min(0f)] private float arriveBefore = 45f;
        [SerializeField, Min(0f)] private float openBefore = 30f;
        [Tooltip("새 손님이 그만 오는 때")]
        [SerializeField, Min(0f)] private float lastArrivalAfter = 30f;
        [Tooltip("게이트가 닫히는 때. 줄에 선 손님은 마저 들어간다")]
        [SerializeField, Min(0f)] private float closeAfter = 45f;

        [Header("줄")]
        [SerializeField, Min(0.3f)] private float queueSpacing = 0.7f;
        [Tooltip("검표 없이 들여보낼 때 한 명씩 보내는 간격(초)")]
        [SerializeField, Min(0f)] private float releaseSeconds = 1.5f;

        [Header("착석 (좌석 기준 좌표)")]
        [Tooltip("앉기 전에 걸어가 서는 곳. 좌석 앞쪽 거리(m)")]
        [SerializeField, Min(0f)] private float standDistance = 0.68f;
        [Tooltip("앉았을 때 손님 발 기준점의 위치")]
        [SerializeField] private Vector3 sitOffset = new Vector3(0f, -0.07f, 0.37f);
        [Tooltip("팔걸이에 올린 오른손목 위치. 왼손은 X를 뒤집는다")]
        [SerializeField] private Vector3 armRestWrist = new Vector3(0.36f, 0.73f, 0.2f);
        [Tooltip("서는 곳과 앉는 곳 사이를 옮기는 시간(초)")]
        [SerializeField, Min(0.01f)] private float sitSlideSeconds = 0.6f;

        public float[] ShowStartHours => showStartHours;
        public float ArriveBefore => arriveBefore;
        public float OpenBefore => openBefore;
        public float LastArrivalAfter => lastArrivalAfter;
        public float CloseAfter => closeAfter;
        public float QueueSpacing => queueSpacing;
        public float ReleaseSeconds => releaseSeconds;
        public float StandDistance => standDistance;
        public Vector3 SitOffset => sitOffset;
        public Vector3 ArmRestWrist => armRestWrist;
        public float SitSlideSeconds => sitSlideSeconds;

        public int NextCustomerCount() => Random.Range(customersPerShow.x, customersPerShow.y + 1);
    }
}
