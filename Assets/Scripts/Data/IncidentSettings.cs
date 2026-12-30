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

        [Header("길 잃은 손님")]
        [Tooltip("상영 시작 뒤 이 사이의 한 시점에 자리에서 일어난다(게임 분)")]
        [SerializeField] private Vector2 lostCustomerWindow = new Vector2(5f, 25f);
        [Tooltip("기다려 주는 시간(초). 카운터에서 기다릴 때와 두고 갔을 때만 줄어든다")]
        [SerializeField, Min(1f)] private float lostPatienceSeconds = 45f;
        [Tooltip("틀린 입구에 데려갔을 때 줄어드는 인내심(전체에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float wrongEntrancePenalty = 0.35f;
        [Tooltip("화장실을 찾는 손님의 비율")]
        [SerializeField, Range(0f, 1f)] private float restroomShare = 0.3f;
        [Tooltip("화장실에 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float restroomSeconds = 6f;
        [Tooltip("따라 걷는 속도(m/s)")]
        [SerializeField, Min(0.1f)] private float followSpeed = 2.8f;
        [Tooltip("이 거리(m) 안이면 서서 기다린다")]
        [SerializeField, Min(0.5f)] private float followNear = 1.4f;
        [Tooltip("이 거리(m)보다 멀어지면 놓친 것으로 보고 제자리에서 기다린다")]
        [SerializeField, Min(1f)] private float followFar = 8f;
        [Tooltip("손님이 버튼에서 이 거리(m) 안에 와야 누를 수 있다")]
        [SerializeField, Min(0.5f)] private float arriveRadius = 3.5f;

        [Header("길 잃은 손님 문구")]
        [SerializeField] private string guidePrompt = "길 안내하기";
        [Tooltip("{0}: 영화 제목")]
        [SerializeField] private string lostTheaterLine = "「{0}」 보다가 나왔는데, 상영관이 어디죠?";
        [SerializeField] private string lostRestroomLine = "화장실이 어디죠?";
        [SerializeField] private string wrongEntranceLine = "여기 아닌데요?";
        [SerializeField] private string arrivedLine = "감사합니다!";
        [SerializeField] private string lostGiveUpLine = "됐어요, 그냥 갈게요.";
        [Tooltip("따라오는 동안 목적지를 다시 말하는 간격(초)")]
        [SerializeField, Min(3f)] private float lostRepeatSeconds = 14f;
        [SerializeField, Min(1f)] private float lineSeconds = 4f;
        [Tooltip("카운터에서 기다리는 손님의 말풍선 그림")]
        [SerializeField] private Sprite lostIcon;

        public float LostPatienceSeconds => lostPatienceSeconds;
        public float WrongEntrancePenalty => wrongEntrancePenalty;
        public float RestroomShare => restroomShare;
        public float RestroomSeconds => restroomSeconds;
        public float FollowSpeed => followSpeed;
        public float FollowNear => followNear;
        public float FollowFar => followFar;
        public float ArriveRadius => arriveRadius;
        public string GuidePrompt => guidePrompt;
        public string LostTheaterLine(string movie) => string.Format(lostTheaterLine, movie);
        public string LostRestroomLine => lostRestroomLine;
        public string WrongEntranceLine => wrongEntranceLine;
        public string ArrivedLine => arrivedLine;
        public string LostGiveUpLine => lostGiveUpLine;
        public float LostRepeatSeconds => lostRepeatSeconds;
        public float LineSeconds => lineSeconds;
        public Sprite LostIcon => lostIcon;
        public float PickLostCustomerTime() => Random.Range(lostCustomerWindow.x, lostCustomerWindow.y);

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
