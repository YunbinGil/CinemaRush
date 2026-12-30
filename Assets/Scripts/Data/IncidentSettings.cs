using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>돌발 이벤트의 시각. 발생 확률과 평판 증감은 <see cref="BalanceTable"/>에 있다.</summary>
    [CreateAssetMenu(fileName = "IncidentSettings", menuName = "CinemaRush/Incident Settings")]
    public class IncidentSettings : ScriptableObject
    {
        [Header("영사 고장 (게임 분)")]
        [Tooltip("상영 시작 뒤 이 사이의 한 시점에 고장 난다. 상영 중 점검이 끝난 뒤로 두면 할 일이 겹치지 않는다")]
        [SerializeField] private Vector2 projectorFaultWindow = new Vector2(35f, 55f);
        [Tooltip("고장 난 뒤 이 시간 안에 고치지 않으면 방치로 남는다")]
        [SerializeField, Min(1f)] private float projectorFaultLimit = 30f;

        [Header("분실물 주인")]
        [Tooltip("보관하거나 버린 뒤 주인이 오기까지(게임 분). 최소·최대")]
        [SerializeField] private Vector2 ownerDelay = new Vector2(20f, 60f);
        [Tooltip("좌석에 남은 뒤 끝내 보관하지 않으면 주인이 오기까지(게임 분). 최소·최대. 청소할 시간이 들어가야 한다")]
        [SerializeField] private Vector2 unstoredOwnerDelay = new Vector2(60f, 90f);
        [Tooltip("영업 종료보다 이만큼(게임 분) 전까지는 온다. 걸어와서 기다릴 시간이 들어가야 한다")]
        [SerializeField, Min(0f)] private float lastOwnerBeforeClose = 50f;
        [Tooltip("카운터에 와서 기다리는 시간(초)")]
        [SerializeField, Min(1f)] private float ownerPatienceSeconds = 60f;
        [Tooltip("물건을 버렸거나 보관하지 않았을 때 기다리는 시간(초)")]
        [SerializeField, Min(1f)] private float noItemOwnerSeconds = 8f;

        [Header("진상 손님 (게임 분)")]
        [Tooltip("올지 판정하는 간격")]
        [SerializeField, Min(1f)] private float rudeCheckInterval = 60f;
        [Tooltip("영업을 시작하고 이만큼 지나 처음 판정한다")]
        [SerializeField, Min(0f)] private float firstRudeAfterOpen = 60f;
        [Tooltip("영업 종료보다 이만큼 전까지만 온다. 걸어와서 난동을 부릴 시간이 들어가야 한다")]
        [SerializeField, Min(0f)] private float lastRudeBeforeClose = 80f;

        [Header("진상 손님의 자리")]
        [Tooltip("진상이 여럿일 때 카운터 앞 자리 사이의 간격(m)")]
        [SerializeField, Min(0.5f)] private float rudeSpotSpacing = 1f;

        [Header("펀치 목격자")]
        [Tooltip("맞는 손님에게서 이 거리(m) 안에서 쳐다보는 중이어야 목격한다")]
        [SerializeField, Min(0f)] private float witnessDistance = 4f;

        [Header("진상 손님의 반격")]
        [Tooltip("발차기가 닿는 거리(m). 이보다 멀어지면 맞지 않는다")]
        [SerializeField, Min(0f)] private float kickReach = 2.6f;
        [Tooltip("발차기에 맞고 조작할 수 없는 시간(초)")]
        [SerializeField, Min(0f)] private float kickStunSeconds = 2f;

        public float KickReach => kickReach;
        public float KickStunSeconds => kickStunSeconds;

        public float WitnessDistance => witnessDistance;
        public float RudeSpotSpacing => rudeSpotSpacing;

        public float RudeCheckInterval => rudeCheckInterval;
        public float FirstRudeAfterOpen => firstRudeAfterOpen;
        public float LastRudeBeforeClose => lastRudeBeforeClose;

        public float LastOwnerBeforeClose => lastOwnerBeforeClose;
        public float OwnerPatienceSeconds => ownerPatienceSeconds;
        public float NoItemOwnerSeconds => noItemOwnerSeconds;
        public float PickOwnerDelay() => Random.Range(ownerDelay.x, ownerDelay.y);
        public float PickUnstoredOwnerDelay() => Random.Range(unstoredOwnerDelay.x, unstoredOwnerDelay.y);

        public float ProjectorFaultLimit => projectorFaultLimit;

        /// <summary>고장 날 시각 하나를 고른다. 상영 시작 기준 게임 분.</summary>
        public float PickProjectorFaultTime() => Random.Range(projectorFaultWindow.x, projectorFaultWindow.y);
    }
}
