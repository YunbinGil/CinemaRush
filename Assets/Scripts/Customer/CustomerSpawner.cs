using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Orders;
using UnityEngine;
using UnityEngine.Pool;
using Random = UnityEngine.Random;

namespace CinemaRush.Customers
{
    /// <summary>
    /// 영업 중 BalanceTable의 유입 간격으로 주문을 만들고, 주문마다 손님 한 명을 풀에서 꺼낸다.
    /// 주문의 호출과 종료를 듣고 그 손님을 움직인다.
    /// </summary>
    public class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] private BalanceTable balance;
        [SerializeField] private CustomerSettings settings;
        [SerializeField] private CustomerAnimationSet animations;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private OrderManager orders;
        [SerializeField] private PickupCrowd crowd;
        [Tooltip("손님 모델 종류. 주문마다 하나를 고른다")]
        [SerializeField] private Customer[] prefabs;
        [Tooltip("상영관에 들어가는 손님(입장 줄)")]
        [SerializeField] private Customer[] theaterPrefabs;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform exitPoint;

        private readonly Dictionary<Order, Customer> customers = new Dictionary<Order, Customer>();
        private readonly Dictionary<Customer, ObjectPool<Customer>> poolOf = new Dictionary<Customer, ObjectPool<Customer>>();
        private readonly List<Customer> active = new List<Customer>();
        private ObjectPool<Customer>[] pools;
        private ObjectPool<Customer>[] theaterPools;
        private float untilNext;
        // 근무 구간(1일차 마무리): 정해진 메뉴로 정해진 수만 받는다. 아니면 candidates가 null.
        private BalanceTable.OrderCandidate[] shiftCandidates;
        private readonly HashSet<Order> shiftWaiting = new HashSet<Order>();
        private int shiftToSpawn;
        private float shiftInterval;
        // 근무 구간에서 콤보를 꼭 넣는 주문이 남은 손님 중 몇 번째인지(남은 수로 센다). 없으면 0.
        private int shiftComboAt;

        /// <summary>근무 구간에서 아직 받아 가거나 떠나지 않은 손님 수(올 손님 포함).</summary>
        public int ShiftRemaining => shiftToSpawn + shiftWaiting.Count;

        /// <summary>근무 구간의 손님 한 명이 받아 가거나 떠났을 때.</summary>
        public event Action ShiftProgressed;

        /// <summary>
        /// <paramref name="candidates"/>에서만 고른 주문을 <paramref name="count"/>건 받고 그만 받는다.
        /// 그중 무작위 한 건은 콤보가 하나 들어간다.
        /// </summary>
        public void BeginShift(BalanceTable.OrderCandidate[] candidates, int count, float firstDelay, float interval)
        {
            shiftCandidates = candidates;
            shiftToSpawn = count;
            shiftInterval = interval;
            shiftComboAt = count > 0 ? Random.Range(1, count + 1) : 0;
            untilNext = firstDelay;
            shiftWaiting.Clear();
        }

        /// <summary>평소 유입으로 되돌린다.</summary>
        public void EndShift()
        {
            shiftCandidates = null;
            shiftToSpawn = 0;
            shiftWaiting.Clear();
        }

        /// <summary>디버그: 남은 손님을 모두 받은 것으로 친다.</summary>
        public void DebugFinishShift()
        {
            shiftToSpawn = 0;
            shiftWaiting.Clear();
            ShiftProgressed?.Invoke();
        }
        // 난동을 부려 다른 손님들이 쳐다보는 손님. 없으면 null.
        private Customer spectacle;
        // 주문이 빠진 직후 수령·만료 이벤트가 이어지므로, 그 손님을 기억해 둔다.
        private (Order order, Customer customer) removed;

        private void Awake()
        {
            pools = Array.ConvertAll(prefabs, CreatePool);
            theaterPools = Array.ConvertAll(theaterPrefabs, CreatePool);
        }

        private void OnEnable()
        {
            gameManager.OnStateChanged += HandleState;
            orders.Created += HandleCreated;
            orders.Called += HandleCalled;
            orders.Removed += HandleRemoved;
            orders.OnOrderCompleted += HandleCompleted;
            orders.OnOrderExpired += HandleExpired;
        }

        private void OnDisable()
        {
            gameManager.OnStateChanged -= HandleState;
            orders.Created -= HandleCreated;
            orders.Called -= HandleCalled;
            orders.Removed -= HandleRemoved;
            orders.OnOrderCompleted -= HandleCompleted;
            orders.OnOrderExpired -= HandleExpired;
        }

        private void Update()
        {
            // 게임 시간이 멈춰 있으면 손님도 들어오지 않는다.
            if (gameManager.State != DayState.Open || !timeManager.IsRunning) return;

            untilNext -= Time.deltaTime * timeManager.Speed;
            if (untilNext > 0f) return;

            float hour = timeManager.GameMinutes / 60f;
            untilNext = shiftCandidates != null ? shiftInterval
                : balance.NextInterval(hour) / ReputationManager.Instance.InflowMultiplier;
            if (orders.Orders.Count >= balance.MaxActiveOrders) return;
            if (shiftCandidates == null)
            {
                if (hour < balance.LastOrderHour) orders.Create();
            }
            else if (shiftToSpawn > 0 && orders.Create(shiftCandidates, shiftToSpawn == shiftComboAt ? 1 : (int?)null) is { } order)
            {
                shiftToSpawn--;
                shiftWaiting.Add(order);
            }
        }

        /// <summary>상영관 손님(입장 줄)을 입구에 꺼낸다. <see cref="SendOut"/>으로 돌려보낸다.</summary>
        public Customer Rent(bool maleOnly = false) => Take(theaterPools, maleOnly);

        private Customer Take(ObjectPool<Customer>[] from, bool maleOnly = false)
        {
            var customer = from[Random.Range(0, from.Length)].Get();
            customer.Spawn(settings, animations, crowd, spawnPoint.position, spawnPoint.rotation, maleOnly);
            active.Add(customer);
            if (spectacle != null) customer.Gawk(spectacle);
            return customer;
        }

        /// <summary>
        /// 지금 고개를 돌려 <paramref name="target"/>을 쳐다보는 손님이 <paramref name="distance"/> 안에 있는지.
        /// 사이에 가리는 것이 없어야 한다.
        /// </summary>
        public bool IsWatched(Customer target, float distance)
        {
            foreach (var other in active)
            {
                // 진상이 여럿이면 다른 진상을 쳐다보던 손님도 눈앞의 일은 본다.
                if (other == target || !other.IsGawking) continue;
                Vector3 to = target.transform.position - other.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > distance * distance) continue;
                if (other.HasSightOf(target)) return true;
            }
            return false;
        }

        /// <summary>다른 손님들이 <paramref name="customer"/>를 가끔 쳐다보게 한다. 그 손님이 나가면 저절로 그만둔다.</summary>
        public void DrawEyes(Customer customer)
        {
            spectacle = customer;
            foreach (var other in active) other.Gawk(other == customer ? null : customer);
        }

        /// <summary>인내심이 다해 지금 나가려는 손님. 그 주문의 손님이 아니면 null.</summary>
        public Customer Expiring(Order order) => removed.order == order ? removed.customer : null;

        /// <summary>
        /// 인내심이 다해 나가려던 손님을 붙잡는다(진상으로 바뀐다). <see cref="OrderManager.OnOrderExpired"/>를 받은 자리에서 부른다.
        /// 그 주문의 손님이 아니면 null.
        /// </summary>
        public Customer Reclaim(Order order)
        {
            if (removed.order != order || removed.customer == null) return null;
            var customer = removed.customer;
            removed = default;
            customer.StayBehind();
            return customer;
        }

        /// <summary>출구로 내보내고, 나가면 풀에 돌려놓는다.</summary>
        public void SendOut(Customer customer) => customer.Leave(exitPoint.position, Release);

        /// <summary>출구로 뛰어 도망가게 하고, 나가면 풀에 돌려놓는다.</summary>
        public void SendFleeing(Customer customer) => customer.Flee(exitPoint.position, Release);

        private ObjectPool<Customer> CreatePool(Customer prefab)
        {
            ObjectPool<Customer> pool = null;
            pool = new ObjectPool<Customer>(
                () =>
                {
                    var customer = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation, transform);
                    customer.gameObject.SetActive(false);
                    poolOf[customer] = pool;
                    return customer;
                },
                actionOnRelease: customer => customer.gameObject.SetActive(false));
            return pool;
        }

        private void HandleCreated(Order order)
        {
            var customer = Take(pools);
            customers[order] = customer;

            Vector3 spot = crowd.Join(customer);
            customer.Enter(spot, from => crowd.FacingFrom(customer, from), () => order.Remaining / order.Patience);
        }

        private void HandleCalled(Order order)
        {
            var zone = orders.ZoneOf(order);
            if (zone == null || !customers.TryGetValue(order, out var customer)) return;

            crowd.Leave(customer);
            var point = zone.CustomerPoint;
            customer.CallToCounter(point.position, point.rotation, () => orders.Complete(order));
        }

        // 수령, 인내심 소진, 마감 모두 여기로 온다.
        private void HandleRemoved(Order order)
        {
            // 마감 때 치우는 주문은 손님을 보낸 것으로 치지 않는다.
            if (gameManager.State == DayState.Open && shiftWaiting.Remove(order)) ShiftProgressed?.Invoke();
            if (!customers.Remove(order, out var customer)) return;
            crowd.Leave(customer);
            SendOut(customer);
            removed = (order, customer);
        }

        private void HandleCompleted(Order order, JudgeResult result)
        {
            if (removed.order != order) return;
            removed.customer.Farewell(result.Success);
            removed.customer.ShowResult(result.Success);
        }

        private void HandleExpired(Order order)
        {
            // 진상으로 바뀌어 붙잡힌 손님은 removed에서 빠져 있다.
            if (removed.order == order) removed.customer.Farewell(false);
        }

        private void Release(Customer customer)
        {
            if (!active.Remove(customer)) return;
            if (customer == spectacle) DrawEyes(null);
            poolOf[customer].Release(customer);
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Open) untilNext = balance.FirstOrderDelaySeconds;
            if (next != DayState.Prep) return;

            // 다음 날 준비: 아직 나가던 손님까지 치운다.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                crowd.Leave(active[i]);
                Release(active[i]);
            }
            customers.Clear();
            removed = default;
        }
    }
}
