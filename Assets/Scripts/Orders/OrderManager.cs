using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Kitchen;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.Orders
{
    /// <summary>
    /// 매점 주문을 만들고 상태를 바꾼다. 번호는 영업일마다 1부터 순서대로 붙고, 새 주문은 CustomerSpawner가 만든다.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        [SerializeField] private BalanceTable balance;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private EconomyManager economy;
        [SerializeField] private ReputationManager reputation;
        [Tooltip("품절로 막은 메뉴는 새 주문에 넣지 않는다")]
        [SerializeField] private SalesBlock salesBlock;

        private readonly List<Order> orders = new List<Order>();
        private readonly Dictionary<Order, List<PickupZone>> zones = new Dictionary<Order, List<PickupZone>>();
        private int nextNumber = 1;

        /// <summary>번호 순서대로의 주문 목록.</summary>
        public IReadOnlyList<Order> Orders => orders;

        /// <summary>주문이 생기거나 상태가 바뀌었을 때.</summary>
        public event Action Changed;
        /// <summary>새 주문이 생겼을 때. 손님을 내보내는 쪽이 듣는다.</summary>
        public event Action<Order> Created;
        /// <summary>주문을 접수했을 때. 영수증 출력이 듣는다.</summary>
        public event Action<Order> Accepted;
        /// <summary>영수증을 다시 뽑아 달라고 했을 때.</summary>
        public event Action<Order> ReprintRequested;
        /// <summary>손님을 호출했을 때.</summary>
        public event Action<Order> Called;
        /// <summary>주문의 픽업존 할당이 생기거나 풀렸을 때.</summary>
        public event Action AssignmentChanged;
        /// <summary>어느 픽업존이든 트레이에 올린 것이 바뀌었을 때. 여러 트레이를 합쳐 보는 쪽이 듣는다.</summary>
        public event Action TraysChanged;
        /// <summary>손님이 트레이를 받아 가 매출이 정해졌을 때.</summary>
        public event Action<Order, JudgeResult> OnOrderCompleted;
        /// <summary>인내심이 다해 손님이 떠났을 때.</summary>
        public event Action<Order> OnOrderExpired;
        /// <summary>마감 때 호출하지 못하고 남은 주문 수.</summary>
        public event Action<int> Unserved;
        /// <summary>어떤 이유로든 주문이 목록에서 빠질 때. 영수증을 치우는 쪽이 듣는다.</summary>
        public event Action<Order> Removed;

        private void OnEnable()
        {
            gameManager.OnStateChanged += HandleState;
            SodaTower.AvailabilityChanged += HandleSodaAvailability;
            Changed += UpdateSodaDemand;
        }

        private void OnDisable()
        {
            gameManager.OnStateChanged -= HandleState;
            SodaTower.AvailabilityChanged -= HandleSodaAvailability;
            Changed -= UpdateSodaDemand;
        }

        private void Update()
        {
            if (gameManager.State != DayState.Open) return;
            // 게임 시간이 멈춰 있으면 주문도 들어오지 않는다.
            if (!timeManager.IsRunning) return;

            TickPatience(Time.deltaTime * timeManager.Speed * PatienceRate);
        }

        /// <summary>주문을 하나 만든다. 받을 수 있는 메뉴가 없으면 만들지 않고 null.</summary>
        public Order Create() => Create(balance.Candidates);

        /// <summary><paramref name="candidates"/>에서 골라 주문을 만든다. 받을 수 있는 것이 없으면 null.</summary>
        public Order Create(BalanceTable.OrderCandidate[] candidates, int? forcedCombos = null)
        {
            var rating = ScreeningManager.Instance != null ? ScreeningManager.Instance.UpcomingRating : null;
            var order = OrderFactory.Create(nextNumber, balance, candidates, salesBlock, rating, forcedCombos);
            if (order == null) return null;
            nextNumber++;
            Add(order);
            return order;
        }

        /// <summary>정해진 콤보로 주문을 만든다(튜토리얼).</summary>
        public Order CreateFixed(ComboData combo, int count)
        {
            var line = new OrderLine(combo, count);
            var order = new Order(nextNumber++, new[] { line }, balance.PatienceFor(line.Price));
            Add(order);
            return order;
        }

        /// <summary>주문 후보 중 탄산 단품으로 한 잔짜리 주문을 만든다(디버그용). 탄산 후보가 없으면 null.</summary>
        public Order CreateDrink()
        {
            foreach (var candidate in balance.Candidates)
            {
                if (candidate.item == null || candidate.item.Category != MenuCategory.Drink) continue;
                var line = new OrderLine(candidate.item, 1);
                var order = new Order(nextNumber++, new[] { line }, balance.PatienceFor(line.Price));
                Add(order);
                return order;
            }
            return null;
        }

        private void Add(Order order)
        {
            orders.Add(order);
            Created?.Invoke(order);
            Changed?.Invoke();
        }

        /// <summary>대기 중인 주문을 접수한다. 대기 상태가 아니면 false.</summary>
        public bool Accept(Order order)
        {
            if (order == null || order.State != OrderState.Waiting) return false;
            order.State = OrderState.Accepted;
            Accepted?.Invoke(order);
            Changed?.Invoke();
            return true;
        }

        /// <summary>접수했고 아직 호출하지 않은 주문인지.</summary>
        public bool CanReprint(Order order) => order != null && order.State == OrderState.Accepted;

        /// <summary>영수증을 한 장 더 뽑는다. 버린 것을 대신하거나, 다른 픽업존에 올려 트레이를 늘릴 때 쓴다.</summary>
        public bool Reprint(Order order)
        {
            if (!CanReprint(order)) return false;
            ReprintRequested?.Invoke(order);
            return true;
        }

        /// <summary>접수해 픽업존에 할당한 주문인지. 탄산이 든 주문은 디스펜서가 한 대라도 켜져 있어야 한다.</summary>
        public bool CanCall(Order order) =>
            order != null && order.State == OrderState.Accepted && zones.ContainsKey(order)
            && (!order.HasSoda || SodaTower.CanFulfillSoda);

        /// <summary>할당한 주문의 손님을 부른다. 누락 품목이 있어도 부를 수 있다.</summary>
        public bool Call(Order order)
        {
            if (!CanCall(order)) return false;
            order.State = OrderState.Called;
            Called?.Invoke(order);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// 접수한 주문에 픽업존을 하나 할당한다. 한 주문에 여러 곳을 붙일 수 있다.
        /// 접수 상태가 아니거나(호출한 뒤 포함) 목록에 없는 주문이면 false.
        /// </summary>
        public bool Assign(Order order, PickupZone zone)
        {
            if (order == null || order.State != OrderState.Accepted || !orders.Contains(order)) return false;
            if (!zones.TryGetValue(order, out var assigned)) zones[order] = assigned = new List<PickupZone>();
            if (!assigned.Contains(zone)) assigned.Add(zone);
            AssignmentChanged?.Invoke();
            return true;
        }

        /// <summary>픽업존의 할당을 푼다.</summary>
        public void Unassign(PickupZone zone)
        {
            Order found = null;
            foreach (var pair in zones)
                if (pair.Value.Contains(zone)) found = pair.Key;
            if (found == null) return;
            var assigned = zones[found];
            assigned.Remove(zone);
            if (assigned.Count == 0) zones.Remove(found);
            AssignmentChanged?.Invoke();
        }

        /// <summary>주문에 가장 먼저 할당한 픽업존. 손님은 여기로 온다. 없으면 null.</summary>
        public PickupZone ZoneOf(Order order) => zones.TryGetValue(order, out var assigned) ? assigned[0] : null;

        public bool IsAssigned(Order order, PickupZone zone) =>
            zones.TryGetValue(order, out var assigned) && assigned.Contains(zone);

        /// <summary>주문에 할당한 모든 트레이의 품목별 수량 합. 할당이 없으면 비어 있다.</summary>
        public Dictionary<ItemData, int> ContentsOf(Order order)
        {
            var total = new Dictionary<ItemData, int>();
            if (order == null || !zones.TryGetValue(order, out var assigned)) return total;
            foreach (var zone in assigned)
            foreach (var pair in zone.Tray.Contents)
            {
                total.TryGetValue(pair.Key, out int sum);
                total[pair.Key] = sum + pair.Value;
            }
            return total;
        }

        public void NotifyTraysChanged() => TraysChanged?.Invoke();

        /// <summary>호출한 손님이 트레이를 받아 간다. 호출한 주문이 아니면 false.</summary>
        public bool Complete(Order order)
        {
            if (order == null || order.State != OrderState.Called || !orders.Contains(order)) return false;
            // Remove가 목록에서 빼기 전에 받아 둔다.
            zones.TryGetValue(order, out var assigned);
            var result = OrderJudge.Judge(order, ContentsOf(order));

            Remove(order);
            economy.AddIncome(MoneySource.ConcessionSales, result.Revenue);
            reputation.Apply(result.Success ? balance.SuccessStars : balance.MissingStars);
            if (assigned != null)
                foreach (var zone in assigned) zone.HandOver();
            OnOrderCompleted?.Invoke(order, result);
            Changed?.Invoke();
            return true;
        }

        private void Expire(Order order)
        {
            Remove(order);
            reputation.Apply(balance.LeaveStars);
            OnOrderExpired?.Invoke(order);
            Changed?.Invoke();
        }

        private void Remove(Order order)
        {
            orders.Remove(order);
            zones.Remove(order);
            Removed?.Invoke(order);
            AssignmentChanged?.Invoke();
        }

        /// <summary>모든 주문의 인내심이 줄어드는 배율. 진상 손님이 난동을 부리는 동안 커진다.</summary>
        public float PatienceRate { get; set; } = 1f;

        // 뒤에서부터 돌아야 도중에 주문이 빠져도 건너뛰지 않는다.
        private void TickPatience(float delta)
        {
            for (int i = orders.Count - 1; i >= 0; i--)
            {
                var order = orders[i];
                if (order.State == OrderState.Called) continue;
                float rate = order.State == OrderState.Waiting ? balance.UnacceptedPatienceRate : 1f;
                order.Remaining = Mathf.Max(0f, order.Remaining - delta * rate);
                if (order.Remaining <= 0f) Expire(order);
            }
        }

        // 디스펜서를 켜거나 끄면 호출할 수 있는 주문이 달라지므로 화면이 다시 읽게 한다.
        private void HandleSodaAvailability() => Changed?.Invoke();

        // 아직 호출하지 않은 탄산 주문 수. 디스펜서가 모두 꺼져 있으면 이 수에 따라 느낌표가 뜬다.
        private void UpdateSodaDemand()
        {
            int count = 0;
            foreach (var order in orders)
                if (order.State != OrderState.Called && order.HasSoda) count++;
            SodaTower.SetPendingSodaOrders(count);
        }

        // 마감 때 호출한 주문은 바로 판정하고, 나머지는 놓친 주문으로 친다(평판은 한도까지만 깎는다).
        private void CloseDay()
        {
            int unserved = 0;
            for (int i = orders.Count - 1; i >= 0; i--)
            {
                var order = orders[i];
                if (order.State == OrderState.Called) Complete(order);
                else
                {
                    Remove(order);
                    unserved++;
                }
            }
            if (unserved > 0)
            {
                reputation.Apply(balance.ClosingLeaveStars(unserved));
                Unserved?.Invoke(unserved);
            }
            Changed?.Invoke();
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Closing) CloseDay();
            if (next != DayState.Prep) return;

            orders.Clear();
            zones.Clear();
            nextNumber = 1;
            Changed?.Invoke();
        }
    }
}
