using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Orders
{
    /// <summary>
    /// 매점 주문을 만들고 상태를 바꾼다. 번호는 영업일마다 1부터 순서대로 붙고, 주문은 영업 중에만 유입된다.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        [SerializeField] private BalanceTable balance;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;

        private readonly List<Order> orders = new List<Order>();
        private int nextNumber = 1;
        private float untilNext;

        /// <summary>번호 순서대로의 주문 목록.</summary>
        public IReadOnlyList<Order> Orders => orders;

        /// <summary>주문이 생기거나 상태가 바뀌었을 때.</summary>
        public event Action Changed;
        /// <summary>주문을 접수했을 때. 영수증 출력이 듣는다.</summary>
        public event Action<Order> Accepted;
        /// <summary>손님을 호출했을 때.</summary>
        public event Action<Order> Called;

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        private void Update()
        {
            if (gameManager.State != DayState.Open) return;
            // 게임 시간이 멈춰 있으면 주문도 들어오지 않는다.
            if (!timeManager.IsRunning) return;

            untilNext -= Time.deltaTime * timeManager.Speed;
            if (untilNext > 0f) return;

            untilNext = balance.NextInterval(timeManager.GameMinutes / 60f);
            if (orders.Count < balance.MaxActiveOrders) Create();
        }

        public Order Create()
        {
            var order = OrderFactory.Create(nextNumber++, balance);
            orders.Add(order);
            Changed?.Invoke();
            return order;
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

        /// <summary>접수한 주문의 손님을 부른다. 누락 품목이 있어도 부를 수 있다.</summary>
        public bool Call(Order order)
        {
            if (order == null || order.State != OrderState.Accepted) return false;
            order.State = OrderState.Called;
            Called?.Invoke(order);
            Changed?.Invoke();
            return true;
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Open) untilNext = balance.FirstOrderDelaySeconds;
            if (next != DayState.Prep) return;

            orders.Clear();
            nextNumber = 1;
            Changed?.Invoke();
        }
    }
}
