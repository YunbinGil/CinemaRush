using System;
using System.Collections.Generic;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.Orders;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 하루 결과를 모아 정산한다. 주문 결과와 사건을 세어 두었다가 영업이 끝나면
    /// 고정비를 빼고 장부를 닫아 <see cref="DayClosed"/>로 넘긴다.
    /// </summary>
    public class SettlementManager : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private EconomyManager economy;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private OrderManager orderManager;
        [SerializeField] private BalanceTable balance;

        private readonly List<IncidentRecord> incidents = new List<IncidentRecord>();
        private readonly List<float> lowStars = new List<float>();
        private int succeeded;
        private int missed;
        private int left;
        private float starsBefore;

        /// <summary>정산 결과가 나왔을 때.</summary>
        public event Action<DayReport> DayClosed;

        private void OnEnable()
        {
            gameManager.OnDayEnded += HandleDayEnded;
            orderManager.OnOrderCompleted += HandleCompleted;
            orderManager.OnOrderExpired += HandleExpired;
            orderManager.Unserved += HandleUnserved;
        }

        private void OnDisable()
        {
            gameManager.OnDayEnded -= HandleDayEnded;
            orderManager.OnOrderCompleted -= HandleCompleted;
            orderManager.OnOrderExpired -= HandleExpired;
            orderManager.Unserved -= HandleUnserved;
        }

        // ReputationManager의 Awake가 시작 평판을 채운 뒤에 읽는다.
        private void Start() => starsBefore = reputation.Stars;

        /// <summary>폐점 기준보다 낮게 끝난 날이 이어진 평점.</summary>
        public IReadOnlyList<float> LowStars => lowStars;

        /// <summary>마지막 정산에서 폐점했는지. 폐점한 정산은 저장하지 않는다.</summary>
        public bool Closed { get; private set; }

        /// <summary>불러오기가 연속 일수를 되살린다.</summary>
        public void RestoreLowStars(IEnumerable<float> stars)
        {
            lowStars.Clear();
            lowStars.AddRange(stars);
        }

        /// <summary>오늘 평판 변화를 세는 기준값.</summary>
        public float StarsBefore => starsBefore;

        /// <summary>불러오기가 평판을 되살린 뒤에 부른다.</summary>
        public void RestoreStarsBefore(float stars) => starsBefore = stars;

        /// <summary>
        /// 돌발 이벤트나 점검의 결과를 남긴다. 평판과 사례금도 여기서 반영하므로 부르는 쪽은 따로 바꾸지 않는다.
        /// </summary>
        public void RecordIncident(IncidentType type, bool resolved, float starsDelta = 0f, int reward = 0)
        {
            float before = reputation.Stars;
            reputation.Apply(starsDelta);
            economy.AddIncome(MoneySource.Reward, reward);
            incidents.Add(new IncidentRecord(type, resolved, reputation.Stars - before, Mathf.Max(0, reward)));
        }

        /// <summary>건수는 늘리지 않고 그 사건 몫으로 평판만 바꾼다(더러운 좌석에 앉은 손님의 불평 등).</summary>
        public void RecordIncidentStars(IncidentType type, float starsDelta)
        {
            float before = reputation.Stars;
            reputation.Apply(starsDelta);
            incidents.Add(new IncidentRecord(type, false, reputation.Stars - before, 0, false));
        }

        private void HandleCompleted(Order order, JudgeResult result)
        {
            if (result.Success) succeeded++;
            else missed++;
        }

        private void HandleExpired(Order order) => left++;

        // 마감 때 남은 주문도 놓친 주문으로 센다.
        private void HandleUnserved(int count) => left += count;

        // 마감 때 호출해 둔 주문은 상태가 바뀌면서 먼저 판정되므로, 여기서는 이미 세어져 있다.
        private void HandleDayEnded(int day)
        {
            RecordLeftTrash();
            economy.Charge(MoneySource.FixedCost, gameManager.Config.DailyFixedCost);
            CountLowStars(day);
            var report = new DayReport(economy.CloseDay(day), starsBefore, reputation.Stars,
                succeeded, missed, left, incidents.ToArray(), lowStars.ToArray(), Closed);

            incidents.Clear();
            succeeded = missed = left = 0;
            starsBefore = reputation.Stars;
            DayClosed?.Invoke(report);
        }

        // 화면에 적는 두 자리로 비교해야 "1.00"으로 보이는 날이 세어지지 않는다.
        private void CountLowStars(int day)
        {
            var config = gameManager.Config;
            bool low = day >= config.ClosureStartDay &&
                Mathf.RoundToInt(reputation.Stars * 100f) < Mathf.RoundToInt(config.ClosureStars * 100f);
            if (low) lowStars.Add(reputation.Stars);
            else lowStars.Clear();
            Closed = lowStars.Count >= config.ClosureDays;
        }

        // 작업대·바닥·손에 남은 쓰레기. 쓰레기통에 버린 것은 이미 없어졌다. 다음 날 또 세지 않게 센 것은 치운다.
        private void RecordLeftTrash()
        {
            int count = 0;
            foreach (var pickup in FindObjectsByType<ItemPickup>())
            {
                if (!balance.IsTrash(pickup.Item) && !Perishable.IsSpoiledFood(pickup.gameObject)) continue;
                count++;
                FreshnessManager.Discard(pickup.gameObject);
            }
            if (count > 0) RecordIncident(IncidentType.LeftTrash, false, balance.LeftTrashStars(count));
        }

#if UNITY_EDITOR
        // 사건 기능이 아직 없어 정산 화면의 특이사항을 확인할 때 쓴다. 플레이 모드에서 컴포넌트 메뉴로 부른다.
        [ContextMenu("테스트: 사건 세 건 남기기")]
        private void RecordTestIncidents()
        {
            RecordIncident(IncidentType.ProjectorFault, false, -0.2f);
            RecordIncident(IncidentType.ScreeningCheck, true);
            RecordIncident(IncidentType.LostItem, true, 0.1f, 5000);
        }
#endif
    }
}
