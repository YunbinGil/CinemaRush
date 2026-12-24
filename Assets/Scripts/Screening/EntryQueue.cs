using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 상영관 입장 줄. 상영 시각에 맞춰 손님을 불러 게이트 앞에 세우고, 게이트가 열리면 앞에서부터 들여보낸다.
    /// 직원(플레이어)이 검표 자리에 있으면 한 명씩 검표를 받고 들어가고, 없으면 그냥 들어간다.
    /// </summary>
    public class EntryQueue : MonoBehaviour
    {
        [SerializeField] private EntrySettings settings;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private ScreenRoom room;
        [SerializeField] private TheaterSeats seats;
        [SerializeField] private TicketCheckpoint checkpoint;
        [SerializeField] private SwingDoor gate;
        [Tooltip("줄 맨 앞")]
        [SerializeField] private Transform queueHead;
        [Tooltip("줄이 뻗어 가는 방향의 한 점")]
        [SerializeField] private Transform queueTail;
        [Tooltip("게이트를 지난 곳")]
        [SerializeField] private Transform gatePassPoint;

        private readonly List<Customer> line = new List<Customer>();
        private readonly Dictionary<Customer, Transform> seatOf = new Dictionary<Customer, Transform>();
        private readonly List<Customer> standing = new List<Customer>();
        private Customer checking;
        // 들여보냈지만 아직 게이트를 지나지 않은 손님 수.
        private int passing;
        private bool active;
        // 디버그로 연 회차는 게임 시계가 멈춰 있어도 흐른다.
        private bool manual;
        // 상영 시작 시각 기준 게임 분.
        private float clock;
        private float nextArrival;
        private float arrivalInterval;
        private int arrivalsLeft;
        private float untilRelease;
        private int nextShow;
        private bool wasScreening;

        public bool IsGateOpen { get; private set; }

        private void Awake() => gate.BlocksFrontAgents = true;

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        /// <summary>시간표와 상관없이 지금 게이트를 열고 손님을 부른다(디버그).</summary>
        public void StartNow()
        {
            if (active) return;
            Begin(-settings.OpenBefore);
            manual = true;
        }

        private void Begin(float from)
        {
            active = true;
            manual = false;
            clock = from;
            arrivalsLeft = settings.NextCustomerCount();
            arrivalInterval = Mathf.Max(0f, settings.LastArrivalAfter - from) / arrivalsLeft;
            nextArrival = from;
            untilRelease = 0f;
        }

        private void Update()
        {
            TickSchedule();
            TickSession();
            TickLine();
            TickScreeningEnd();

            IsGateOpen = active && clock >= -settings.OpenBefore && (clock < settings.CloseAfter || line.Count > 0 || checking != null);
            gate.BlocksFrontAgents = !IsGateOpen && passing == 0;
        }

        private void TickSchedule()
        {
            if (active || gameManager.State != DayState.Open) return;

            var hours = settings.ShowStartHours;
            float now = timeManager.GameMinutes;
            // 문 닫을 때가 지난 회차(디버그로 시각을 건너뛴 경우)는 건너뛴다.
            while (nextShow < hours.Length && now > hours[nextShow] * 60f + settings.CloseAfter) nextShow++;
            if (nextShow >= hours.Length || now < hours[nextShow] * 60f - settings.ArriveBefore) return;

            Begin(now - hours[nextShow] * 60f);
            nextShow++;
        }

        private void TickSession()
        {
            if (!active || !(manual || timeManager.IsRunning)) return;

            clock += Time.deltaTime * timeManager.Speed * 60f / gameManager.Config.SecondsPerGameHour;
            while (arrivalsLeft > 0 && clock >= nextArrival && clock <= settings.LastArrivalAfter)
            {
                arrivalsLeft--;
                nextArrival += arrivalInterval;
                Arrive();
            }

            if (clock >= settings.CloseAfter && line.Count == 0 && checking == null) active = false;
        }

        private void Arrive()
        {
            if (!seats.TryReserve(out var seat)) return;

            var customer = spawner.Rent();
            seatOf[customer] = seat;
            line.Add(customer);
            MoveToSlot(line.Count - 1);
        }

        private void MoveToSlot(int index)
        {
            Vector3 back = queueTail.position - queueHead.position;
            back.y = 0f;
            back.Normalize();
            line[index].Queue(queueHead.position + back * (settings.QueueSpacing * index), Quaternion.LookRotation(-back));
        }

        private void TickLine()
        {
            untilRelease -= Time.deltaTime;

            // 검표 중에 직원이 자리를 비우면 그 손님은 그냥 들어간다.
            if (checking != null && !checkpoint.StaffPresent) Admit(checking);
            if (!IsGateOpen || checking != null || line.Count == 0 || untilRelease > 0f) return;

            var head = line[0];
            if (!head.Settled) return;

            line.RemoveAt(0);
            for (int i = 0; i < line.Count; i++) MoveToSlot(i);

            if (!checkpoint.StaffPresent)
            {
                Admit(head);
                return;
            }

            checking = head;
            var point = checkpoint.CustomerPoint;
            head.WalkTo(point.position, point.rotation, () => head.AwaitCheck(() => Admit(head)));
        }

        private void Admit(Customer customer)
        {
            if (checking == customer) checking = null;
            customer.CancelCheck();
            untilRelease = settings.ReleaseSeconds;
            passing++;
            customer.WalkTo(gatePassPoint.position, gatePassPoint.rotation, () =>
            {
                passing--;
                TakeSeat(customer);
            });
        }

        private void TakeSeat(Customer customer)
        {
            var seat = seatOf[customer];
            Vector3 wrist = settings.ArmRestWrist;
            // 의자 크기를 바꿔도 수치가 m 그대로이게 스케일을 뺀다.
            customer.Sit(seat.position + seat.forward * settings.StandDistance, seat.position + seat.rotation * settings.SitOffset,
                seat.rotation, seat.position + seat.rotation * new Vector3(-wrist.x, wrist.y, wrist.z),
                seat.position + seat.rotation * wrist, settings.SitSlideSeconds);
        }

        // 상영이 끝나면 앉아 있는 손님이 일어나 나간다.
        private void TickScreeningEnd()
        {
            bool ended = wasScreening && !room.IsScreening;
            wasScreening = room.IsScreening;
            if (!ended) return;

            standing.Clear();
            foreach (var pair in seatOf)
                if (pair.Key.State == CustomerState.Seated) standing.Add(pair.Key);

            foreach (var customer in standing)
            {
                var seat = seatOf[customer];
                seatOf.Remove(customer);
                customer.StandUp(seat.position + seat.forward * settings.StandDistance, settings.SitSlideSeconds, () =>
                {
                    seats.Release(seat);
                    spawner.SendOut(customer);
                });
            }
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Open) nextShow = 0;
            if (next != DayState.Prep) return;

            // 다음 날 준비: 손님 자체는 CustomerSpawner가 거둔다.
            line.Clear();
            seatOf.Clear();
            seats.Clear();
            checking = null;
            passing = 0;
            active = false;
        }
    }
}
