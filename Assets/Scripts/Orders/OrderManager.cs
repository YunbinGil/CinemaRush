using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Kitchen;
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

        private readonly List<Order> orders = new List<Order>();
        private readonly Dictionary<Order, PickupZone> zones = new Dictionary<Order, PickupZone>();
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
        /// <summary>손님이 트레이를 받아 가 매출이 정해졌을 때.</summary>
        public event Action<Order, JudgeResult> OnOrderCompleted;
        /// <summary>인내심이 다해 손님이 떠났을 때.</summary>
        public event Action<Order> OnOrderExpired;
        /// <summary>어떤 이유로든 주문이 목록에서 빠질 때. 영수증을 치우는 쪽이 듣는다.</summary>
        public event Action<Order> Removed;

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        private void Update()
        {
            if (gameManager.State != DayState.Open) return;
            // 게임 시간이 멈춰 있으면 주문도 들어오지 않는다.
            if (!timeManager.IsRunning) return;

            TickPatience(Time.deltaTime * timeManager.Speed);
        }

        public Order Create()
        {
            var order = OrderFactory.Create(nextNumber++, balance);
            Add(order);
            return order;
        }

        /// <summary>주문 후보 중 음료 단품으로 한 잔짜리 주문을 만든다(디버그용). 음료 후보가 없으면 null.</summary>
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

        /// <summary>접수했고 영수증이 아직 픽업존에 붙지 않은 주문인지.</summary>
        public bool CanReprint(Order order) =>
            order != null && order.State == OrderState.Accepted && !zones.ContainsKey(order);

        /// <summary>버렸거나 잃어버린 영수증을 다시 뽑는다.</summary>
        public bool Reprint(Order order)
        {
            if (!CanReprint(order)) return false;
            ReprintRequested?.Invoke(order);
            return true;
        }

        /// <summary>접수해 픽업존에 할당한 주문인지.</summary>
        public bool CanCall(Order order) =>
            order != null && order.State == OrderState.Accepted && zones.ContainsKey(order);

        /// <summary>할당한 주문의 손님을 부른다. 누락 품목이 있어도 부를 수 있다.</summary>
        public bool Call(Order order)
        {
            if (!CanCall(order)) return false;
            order.State = OrderState.Called;
            Called?.Invoke(order);
            Changed?.Invoke();
            return true;
        }

        /// <summary>접수한 주문을 픽업존에 할당한다. 대기 중이거나 목록에 없는 주문이면 false.</summary>
        public bool Assign(Order order, PickupZone zone)
        {
            if (order == null || order.State == OrderState.Waiting || !orders.Contains(order)) return false;
            zones[order] = zone;
            AssignmentChanged?.Invoke();
            return true;
        }

        /// <summary>픽업존의 할당을 푼다.</summary>
        public void Unassign(PickupZone zone)
        {
            Order found = null;
            foreach (var pair in zones)
                if (pair.Value == zone) found = pair.Key;
            if (found == null) return;
            zones.Remove(found);
            AssignmentChanged?.Invoke();
        }

        /// <summary>주문이 할당된 픽업존. 없으면 null.</summary>
        public PickupZone ZoneOf(Order order) => zones.TryGetValue(order, out var zone) ? zone : null;

        /// <summary>호출한 손님이 트레이를 받아 간다. 호출한 주문이 아니면 false.</summary>
        public bool Complete(Order order)
        {
            if (order == null || order.State != OrderState.Called || !orders.Contains(order)) return false;
            var zone = ZoneOf(order);
            var result = OrderJudge.Judge(order, zone != null ? zone.Tray.Contents : null);

            Remove(order);
            economy.AddIncome(result.Revenue);
            reputation.Apply(result.Success ? balance.SuccessStars : balance.MissingStars);
            if (zone != null) zone.HandOver();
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

        // 마감 때 호출한 주문은 바로 판정하고, 나머지는 벌점 없이 지운다.
        private void CloseDay()
        {
            for (int i = orders.Count - 1; i >= 0; i--)
            {
                var order = orders[i];
                if (order.State == OrderState.Called) Complete(order);
                else Remove(order);
            }
            Changed?.Invoke();
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Settlement) CloseDay();
            if (next != DayState.Prep) return;

            orders.Clear();
            zones.Clear();
            nextNumber = 1;
            Changed?.Invoke();
        }
    }
}
