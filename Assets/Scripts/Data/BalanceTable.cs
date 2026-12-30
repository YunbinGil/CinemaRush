using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 밸런스 수치. 매점 주문 유입과 구성, 인내심, 평판 증감과 평판 효과를 담는다. 이후 이슈에서 항목을 더한다.
    /// </summary>
    [CreateAssetMenu(fileName = "BalanceTable", menuName = "CinemaRush/Balance Table")]
    public class BalanceTable : ScriptableObject
    {
        /// <summary>주문에 나올 수 있는 품목 하나. 콤보와 단품 중 하나만 채운다.</summary>
        [Serializable]
        public struct OrderCandidate
        {
            public ComboData combo;
            public MenuItemData item;
            [Min(0f)] public float weight;
            [Min(1)] public int minCount;
            [Min(1)] public int maxCount;
        }

        /// <summary>손님이 일어난 좌석 하나에 그 일이 생길 확률. 종류마다 따로 굴린다.</summary>
        [Serializable]
        public struct SeatChance
        {
            public SeatEventKind kind;
            [Range(0f, 1f)] public float chance;
        }

        [Header("주문 유입")]
        [Tooltip("영업 시작 후 첫 주문까지(현실 초)")]
        [SerializeField, Min(0f)] private float firstOrderDelaySeconds = 5f;
        [Tooltip("이 시각(시)부터는 새 주문을 받지 않는다. 21.5면 21:30")]
        [SerializeField, Range(0f, 24f)] private float lastOrderHour = 21.5f;
        [Tooltip("가로축: 게임 시각(시), 세로축: 다음 주문까지의 간격(현실 초)")]
        [SerializeField] private AnimationCurve orderIntervalByHour = AnimationCurve.Constant(0f, 24f, 30f);
        [Tooltip("간격에 곱하는 무작위 폭. 0.2면 ±20%")]
        [SerializeField, Range(0f, 0.9f)] private float intervalJitter = 0.2f;
        [Tooltip("접수·호출 대기를 합쳐 이 수가 쌓이면 새 주문을 만들지 않는다")]
        [SerializeField, Min(1)] private int maxActiveOrders = 8;

        [Header("주문 구성")]
        [SerializeField] private OrderCandidate[] candidates;
        [Tooltip("콤보가 없는 주문의 단품 종류 수. 최소")]
        [SerializeField, Min(1)] private int minLines = 1;
        [Tooltip("콤보가 없는 주문의 단품 종류 수. 최대")]
        [SerializeField, Min(1)] private int maxLines = 2;
        [Tooltip("한 주문의 콤보가 0·1·2개일 비중")]
        [SerializeField] private Vector3 comboCountWeights = new Vector3(30f, 65f, 5f);
        [Tooltip("곧 입장하는 영화가 전체관람가일 때의 콤보 0·1·2개 비중")]
        [SerializeField] private Vector3 allRatedComboCountWeights = new Vector3(20f, 70f, 10f);
        [Tooltip("콤보가 하나인 주문에 단품이 하나 붙을 확률")]
        [SerializeField, Range(0f, 1f)] private float extraSingleChance = 0.3f;
        [Tooltip("최대 2개까지인 후보가 2개로 나올 확률")]
        [SerializeField, Range(0f, 1f)] private float doubleCountChance = 0.2f;
        [Tooltip("한 주문의 품목 수 상한. 콤보 구성품까지 센다")]
        [SerializeField, Min(1)] private int maxItemsPerOrder = 8;
        [Tooltip("곧 입장하는 영화가 청불일 때 더 자주 나오는 단품")]
        [SerializeField] private MenuItemData adultBoostItem;
        [Tooltip("위 단품의 가중치에 곱하는 값")]
        [SerializeField, Min(0f)] private float adultBoost = 3f;

        [Header("남은 쓰레기")]
        [Tooltip("영업이 끝날 때 쓰레기통 밖에 남아 있으면 감점하는 품목. 상한 음식은 적지 않아도 센다")]
        [SerializeField] private ItemData[] trashItems = Array.Empty<ItemData>();
        [Tooltip("남은 쓰레기 하나마다 더하는 평판")]
        [SerializeField] private float leftTrashStars = -0.05f;
        [Tooltip("하루에 남은 쓰레기로 깎는 평판의 한도")]
        [SerializeField] private float leftTrashLimit = -0.3f;

        [Header("손님")]
        [Tooltip("손님이 기다리는 기본 시간(초)")]
        [SerializeField, Min(1f)] private float patienceSeconds = 90f;
        [Tooltip("주문 금액 1,000원마다 더 기다리는 시간(초)")]
        [SerializeField, Min(0f)] private float patiencePerThousand = 3f;
        [Tooltip("접수하기 전 주문의 인내심이 줄어드는 속도. 1이면 접수한 주문과 같다")]
        [SerializeField, Range(0.05f, 1f)] private float unacceptedPatienceRate = 0.5f;

        [Header("평판")]
        [SerializeField, Range(0f, 5f)] private float startingStars = 3f;
        [Tooltip("필수 품목을 모두 받았을 때 더하는 값")]
        [SerializeField] private float successStars = 0.05f;
        [Tooltip("필수 품목이 빠진 채 받았을 때 더하는 값")]
        [SerializeField] private float missingStars = -0.2f;
        [Tooltip("인내심이 다해 떠났을 때 더하는 값")]
        [SerializeField] private float leaveStars = -0.2f;
        [Tooltip("마감 때 남은 주문들로 깎는 평판의 한도. 한 건은 위의 값과 같다")]
        [SerializeField] private float closingLeaveLimit = -1f;
        [Tooltip("상영 중 점검을 정확히 보고했을 때 더하는 값")]
        [SerializeField] private float checkDoneStars = 0.1f;
        [Tooltip("상영 중 점검을 제한 시간 안에 보고하지 못했을 때 더하는 값")]
        [SerializeField] private float checkMissedStars = -0.2f;
        [Tooltip("보고에서 빠뜨린 이상 하나마다 더하는 값")]
        [SerializeField] private float checkOverlookedStars = -0.15f;
        [Tooltip("없는 이상을 있다고 보고한 항목 하나마다 더하는 값")]
        [SerializeField] private float checkFalseAlarmStars = -0.05f;
        [Tooltip("보고한 온도·화면 이상을 상영이 끝날 때까지 고치지 않았을 때 하나마다 더하는 값")]
        [SerializeField] private float checkUnfixedStars = -0.15f;
        [Tooltip("상영 한 번마다 온도 이상이 있을 확률")]
        [SerializeField, Range(0f, 1f)] private float temperatureAnomalyChance = 0.15f;
        [Tooltip("상영 한 번마다 화면 이상(흔들림)이 있을 확률")]
        [SerializeField, Range(0f, 1f)] private float screenAnomalyChance = 0.1f;
        [Tooltip("상영 한 번마다 소리 이상이 있을 확률")]
        [SerializeField, Range(0f, 1f)] private float soundAnomalyChance = 0.1f;

        [Header("평판 효과")]
        [Tooltip("가로축: 별점, 세로축: 손님 유입 배율(매점 주문 빈도와 상영관 관객 수)")]
        [SerializeField] private AnimationCurve inflowByStars = new AnimationCurve(
            new Keyframe(1f, 0.7f, 0.15f, 0.15f), new Keyframe(5f, 1.3f, 0.15f, 0.15f));
        [Tooltip("가로축: 별점, 세로축: 티켓값 배율")]
        [SerializeField] private AnimationCurve ticketByStars = new AnimationCurve(
            new Keyframe(1f, 0.9f, 0.05f, 0.05f), new Keyframe(5f, 1.1f, 0.05f, 0.05f));
        [Tooltip("배율을 곱한 티켓값을 맞추는 단위(원)")]
        [SerializeField, Min(1)] private int ticketPriceStep = 100;

        [Header("돌발 이벤트")]
        [Tooltip("상영 한 번마다 영사기가 고장 날 확률")]
        [SerializeField, Range(0f, 1f)] private float projectorFaultChance = 0.25f;
        [Tooltip("영사 고장을 제한 시간 안에 고쳤을 때 더하는 평판")]
        [SerializeField] private float projectorFixedStars;
        [Tooltip("영사 고장을 방치했을 때 더하는 평판")]
        [SerializeField] private float projectorMissedStars = -0.3f;

        [Tooltip("상영 한 번마다 길 잃은 손님이 나올 확률")]
        [SerializeField, Range(0f, 1f)] private float lostCustomerChance = 0.1f;
        [Tooltip("한 번에 맞는 입구로 데려다줬을 때 더하는 평판")]
        [SerializeField] private float lostCustomerGuidedStars = 0.1f;
        [Tooltip("틀린 입구로 데려갈 때마다 더하는 평판")]
        [SerializeField] private float lostCustomerWrongStars = -0.05f;
        [Tooltip("인내심이 다해 떠났을 때 더하는 평판")]
        [SerializeField] private float lostCustomerGaveUpStars = -0.15f;

        [Header("표 사는 손님")]
        [Tooltip("상영이 하나 시작할 때마다 손님이 올 확률")]
        [SerializeField, Range(0f, 1f)] private float ticketCustomerChance = 0.25f;
        [SerializeField] private float ticketSoldStars = 0.05f;
        [SerializeField] private float ticketGaveUpStars = -0.1f;
        [Tooltip("눅눅한 팝콘을 바꿔 달라는 손님이 상영마다 올 확률")]
        [SerializeField, Range(0f, 1f)] private float popcornComplaintChance = 0.2f;
        [SerializeField] private float refillResolvedStars = 0.05f;
        [SerializeField] private float refillGaveUpStars = -0.2f;
        [Tooltip("음료 맛이 이상하다는 손님이 상영마다 올 확률")]
        [SerializeField, Range(0f, 1f)] private float drinkComplaintChance = 0.15f;
        [SerializeField] private float drinkResolvedStars = 0.1f;
        [SerializeField] private float drinkGaveUpStars = -0.2f;

        [Header("퇴장 청소")]
        [SerializeField] private SeatChance[] seatEventChance =
        {
            new SeatChance { kind = SeatEventKind.Sheet, chance = 0.1f },
            new SeatChance { kind = SeatEventKind.Popcorn, chance = 0.2f },
            new SeatChance { kind = SeatEventKind.Drink, chance = 0.15f },
            new SeatChance { kind = SeatEventKind.Trash, chance = 0.3f },
            new SeatChance { kind = SeatEventKind.LostItem, chance = 0.025f },
        };
        [Tooltip("다음 상영이 시작하기 전에 모두 치웠을 때 더하는 평판")]
        [SerializeField] private float cleanDoneStars = 0.1f;
        [Tooltip("다음 상영이 시작할 때(마지막 회차는 영업 종료) 남아 있으면 더하는 평판")]
        [SerializeField] private float cleanMissedStars = -0.2f;
        [Tooltip("안 치운 좌석에 다음 손님이 앉을 때마다 더하는 평판")]
        [SerializeField] private float dirtySeatStars = -0.05f;

        [Header("분실물 주인")]
        [Tooltip("돌려주었을 때 더하는 평판")]
        [SerializeField] private float lostReturnedStars = 0.1f;
        [Tooltip("주인이 기다리다 떠났을 때 더하는 평판")]
        [SerializeField] private float lostGaveUpStars = -0.1f;
        [Tooltip("쓰레기통에 버렸을 때 더하는 평판")]
        [SerializeField] private float lostThrownStars = -0.2f;
        [Tooltip("줍지 않았거나 보관하지 않아 주인이 화내고 떠났을 때 더하는 평판. 주인이 오기 전에 영업이 끝나도 같다")]
        [SerializeField] private float lostLeftStars = -0.2f;
        [Tooltip("사례금(원). 최소·최대")]
        [SerializeField] private Vector2Int lostReward = new Vector2Int(3000, 10000);
        [Tooltip("사례금은 최소에서 이 단위(원)로 커진다")]
        [SerializeField, Min(1)] private int lostRewardStep = 1000;

        [Header("진상 손님")]
        [Tooltip("등장 판정(IncidentSettings의 간격)마다 진상이 올 확률")]
        [SerializeField, Range(0f, 1f)] private float rudeCustomerChance = 0.35f;
        [Tooltip("동시에 난동을 부릴 수 있는 진상 수. 종류마다 한 명까지다")]
        [SerializeField, Min(1)] private int maxRudeCustomers = 4;
        [Tooltip("난동 중에 주문 손님의 인내심이 줄어드는 배율. 여러 명이어도 겹치지 않는다")]
        [SerializeField, Min(1f)] private float rudePatienceRate = 1.5f;
        [Tooltip("매니저가 돌려보냈을 때 더하는 평판")]
        [SerializeField] private float rudeSentAwayStars;
        [Tooltip("아무도 못 볼 때 때려서 쫓아냈을 때 더하는 평판")]
        [SerializeField] private float rudePunchedStars;
        [Tooltip("때리는 것을 다른 손님이 보았을 때 더하는 평판. 본 사람이 여럿이어도 한 번만 더한다")]
        [SerializeField] private float rudeWitnessedStars = -0.15f;
        [Tooltip("말리지 않아 스스로 떠났을 때 더하는 평판")]
        [SerializeField] private float rudeGaveUpStars = -0.2f;

        public float FirstOrderDelaySeconds => firstOrderDelaySeconds;
        public int MaxActiveOrders => maxActiveOrders;
        public OrderCandidate[] Candidates => candidates;
        public int MinLines => minLines;
        public int MaxLines => Mathf.Max(minLines, maxLines);
        public Vector3 ComboCountWeights(bool allRated) => allRated ? allRatedComboCountWeights : comboCountWeights;
        public float ExtraSingleChance => extraSingleChance;
        public float DoubleCountChance => doubleCountChance;
        public int MaxItemsPerOrder => maxItemsPerOrder;
        public MenuItemData AdultBoostItem => adultBoostItem;
        public float AdultBoost => adultBoost;
        public float InflowMultiplier(float stars) => Mathf.Max(0.1f, inflowByStars.Evaluate(stars));
        public float TicketMultiplier(float stars) => Mathf.Max(0f, ticketByStars.Evaluate(stars));
        public int TicketPrice(int basePrice, float stars) =>
            Mathf.RoundToInt(basePrice * TicketMultiplier(stars) / ticketPriceStep) * ticketPriceStep;
        /// <summary>마감 때 주문 <paramref name="count"/>건이 남았을 때 더하는 평판(음수).</summary>
        public float ClosingLeaveStars(int count) => Mathf.Max(closingLeaveLimit, leaveStars * count);
        public int MaxRudeCustomers => maxRudeCustomers;
        /// <summary>주문 금액이 클수록 오래 기다린다.</summary>
        public float PatienceFor(int price) => patienceSeconds + patiencePerThousand * price / 1000f;
        public float UnacceptedPatienceRate => unacceptedPatienceRate;
        public float StartingStars => startingStars;
        public bool IsTrash(ItemData item) => Array.IndexOf(trashItems, item) >= 0;
        /// <summary>쓰레기 <paramref name="count"/>개를 남겼을 때 더하는 평판(음수).</summary>
        public float LeftTrashStars(int count) => Mathf.Max(leftTrashLimit, leftTrashStars * count);
        public float SuccessStars => successStars;
        public float MissingStars => missingStars;
        public float LeaveStars => leaveStars;
        public float CheckDoneStars => checkDoneStars;
        public float CheckMissedStars => checkMissedStars;
        public float CheckOverlookedStars => checkOverlookedStars;
        public float CheckFalseAlarmStars => checkFalseAlarmStars;
        public float CheckUnfixedStars => checkUnfixedStars;
        public float TemperatureAnomalyChance => temperatureAnomalyChance;
        public float ScreenAnomalyChance => screenAnomalyChance;
        public float SoundAnomalyChance => soundAnomalyChance;
        /// <summary>이 시각부터는 새 매점 주문을 받지 않는다.</summary>
        public float LastOrderHour => lastOrderHour;
        public float ProjectorFaultChance => projectorFaultChance;
        public float ProjectorFixedStars => projectorFixedStars;
        public float ProjectorMissedStars => projectorMissedStars;
        public float TicketCustomerChance => ticketCustomerChance;
        public float TicketSoldStars => ticketSoldStars;
        public float TicketGaveUpStars => ticketGaveUpStars;
        public float PopcornComplaintChance => popcornComplaintChance;
        public float RefillResolvedStars => refillResolvedStars;
        public float RefillGaveUpStars => refillGaveUpStars;
        public float DrinkComplaintChance => drinkComplaintChance;
        public float DrinkResolvedStars => drinkResolvedStars;
        public float DrinkGaveUpStars => drinkGaveUpStars;
        public float LostCustomerChance => lostCustomerChance;
        public float LostCustomerGuidedStars => lostCustomerGuidedStars;
        public float LostCustomerWrongStars => lostCustomerWrongStars;
        public float LostCustomerGaveUpStars => lostCustomerGaveUpStars;
        public float CleanDoneStars => cleanDoneStars;
        public float CleanMissedStars => cleanMissedStars;
        public float DirtySeatStars => dirtySeatStars;
        public float LostReturnedStars => lostReturnedStars;
        public float LostGaveUpStars => lostGaveUpStars;
        public float LostThrownStars => lostThrownStars;
        public float LostLeftStars => lostLeftStars;
        public float RudeCustomerChance => rudeCustomerChance;
        public float RudePatienceRate => rudePatienceRate;
        public float RudeSentAwayStars => rudeSentAwayStars;
        public float RudePunchedStars => rudePunchedStars;
        public float RudeWitnessedStars => rudeWitnessedStars;
        public float RudeGaveUpStars => rudeGaveUpStars;
        public int PickLostReward() =>
            lostReward.x + UnityEngine.Random.Range(0, (lostReward.y - lostReward.x) / lostRewardStep + 1) * lostRewardStep;

        /// <summary>좌석 하나에 그 일이 생길 확률. 표에 없으면 0.</summary>
        public float SeatEventChance(SeatEventKind kind) => Array.Find(seatEventChance, entry => entry.kind == kind).chance;

        /// <summary><paramref name="hour"/> 시각의 다음 주문 간격(초). 무작위 폭까지 적용한다.</summary>
        public float NextInterval(float hour)
        {
            float jitter = UnityEngine.Random.Range(1f - intervalJitter, 1f + intervalJitter);
            return Mathf.Max(1f, orderIntervalByHour.Evaluate(hour) * jitter);
        }
    }
}
