using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.UI;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 상영관 입장 줄. 모든 관이 하나를 함께 쓴다. <see cref="ScreeningManager"/>가 회차를 열면 손님을 불러
    /// 게이트 앞에 세우고, 게이트가 열리면 앞에서부터 들여보내 그 회차의 관에 앉힌다.
    /// 청불 회차의 손님은 직원(플레이어)이 검표 자리에 있으면 한 명씩 신분증을 보이고, 통과해야 들어간다.
    /// 일반 영화 손님과 직원이 없을 때의 손님은 그냥 들어간다. 들어가면 안 되는 손님이 들어가면 티켓 매출이 없다.
    /// </summary>
    public class EntryQueue : MonoBehaviour
    {
        [SerializeField] private EntrySettings settings;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private TicketCheckpoint checkpoint;
        [SerializeField] private AgeCheckSettings ageSettings;
        [SerializeField] private AgeCheckMinigame minigame;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private SwingDoor gate;
        [Tooltip("줄 맨 앞")]
        [SerializeField] private Transform queueHead;
        [Tooltip("줄이 뻗어 가는 방향의 한 점")]
        [SerializeField] private Transform queueTail;
        [Tooltip("게이트를 지난 곳")]
        [SerializeField] private Transform gatePassPoint;

        // 아직 오는 중인 회차의 손님.
        private class Arrivals
        {
            public ScreeningSession Session;
            public int Left;
            public float Next;
            public float Interval;
        }

        private struct Ticket
        {
            public ScreeningSession Session;
            public Seat Seat;
            // 청불 회차의 손님만 있다. 처음 검표할 때까지 신분증 내용은 정해진 유형뿐이다.
            public VisitorKind Kind;
        }

        private readonly List<Arrivals> arrivals = new List<Arrivals>();
        // 게이트가 아직 닫힐 때가 안 된 회차.
        private readonly List<ScreeningSession> admitting = new List<ScreeningSession>();
        private readonly List<Customer> line = new List<Customer>();
        private readonly Dictionary<Customer, Ticket> tickets = new Dictionary<Customer, Ticket>();
        // 들여보냈지만 아직 게이트를 지나지 않은 손님.
        private readonly HashSet<Customer> passing = new HashSet<Customer>();
        private readonly List<Customer> closing = new List<Customer>();
        // 길을 잃어 자리를 비운 손님. 좌석은 그대로 잡아 둔다.
        private readonly HashSet<Customer> lent = new HashSet<Customer>();
        private readonly List<Customer> candidates = new List<Customer>();
        // 표를 미리 사고 그 회차가 입장을 시작하기를 기다리는 손님.
        private readonly List<Customer> holding = new List<Customer>();
        private Customer checking;
        private float untilRelease;
        private int scriptIndex;

        public bool IsGateOpen { get; private set; }

        /// <summary>디버그: 값이 있으면 다음 신분증 확인부터 손님을 이 유형으로 본다.</summary>
        public VisitorKind? DebugKind { get; set; }

        /// <summary>
        /// 값이 있으면 청불 회차의 손님 수와 유형이 이 목록을 따르고, 직원이 검표 자리에 있을 때만 들어간다(튜토리얼).
        /// </summary>
        public IReadOnlyList<VisitorKind> Script { get; set; }
        /// <summary><see cref="Script"/>에서 검표를 틀렸을 때 보여 줄 말. 그 손님은 다시 검표한다.</summary>
        public Func<VisitorKind, string> ScriptHint { get; set; }

        /// <summary>이 회차의 손님이 모두 와서 앉았는지(거절한 손님은 빼고).</summary>
        public bool AllSeated(ScreeningSession session)
        {
            foreach (var batch in arrivals)
                if (batch.Session == session) return false;
            foreach (var pair in tickets)
                if (pair.Value.Session == session && pair.Key.State != CustomerState.Seated) return false;
            return true;
        }

        /// <summary>손님 한 명이 입장했을 때. 뒤의 값은 티켓 매출로 치는지.</summary>
        public event Action<ScreeningSession, bool> Admitted;
        /// <summary>손님이 좌석에 앉았을 때.</summary>
        public event Action<ScreeningSession, Seat> Seated;
        /// <summary>상영이 끝나 앉아 있던 손님이 일어났을 때.</summary>
        public event Action<ScreeningSession, Seat> Vacated;

        /// <summary>빌려준 손님을 상영이 끝나 거둘 때. 빌린 쪽은 더 움직이지 않는다.</summary>
        public event Action<Customer> Recalled;

        private void Awake() => gate.BlocksFrontAgents = true;

        /// <summary>그 회차에 빌려줄 수 있는(앉아 있는) 손님이 있는지.</summary>
        public bool CanLend(ScreeningSession session)
        {
            foreach (var pair in tickets)
                if (pair.Value.Session == session && pair.Key.State == CustomerState.Seated && !lent.Contains(pair.Key))
                    return true;
            return false;
        }

        /// <summary>
        /// 그 회차에 앉아 있는 손님 한 명을 일으켜 빌려준다. 다 일어서면 <paramref name="onStood"/>를 부른다.
        /// <see cref="Return"/>이나 <see cref="Dismiss"/>로 돌려줘야 한다. 빌려줄 손님이 없으면 null.
        /// </summary>
        public Customer Lend(ScreeningSession session, Action<Customer> onStood)
        {
            candidates.Clear();
            foreach (var pair in tickets)
                if (pair.Value.Session == session && pair.Key.State == CustomerState.Seated && !lent.Contains(pair.Key))
                    candidates.Add(pair.Key);
            if (candidates.Count == 0) return null;

            var customer = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            var seat = tickets[customer].Seat.transform;
            lent.Add(customer);
            // 돌아다니는 동안에는 게이트를 막지 않는다.
            passing.Add(customer);
            customer.StandUp(seat.position + seat.forward * settings.StandDistance, settings.SitSlideSeconds,
                () => onStood(customer));
            return customer;
        }

        /// <summary>빌려준 손님이 지금 자리에서 걸어가 다시 앉는다.</summary>
        public void Return(Customer customer)
        {
            if (lent.Remove(customer) && tickets.ContainsKey(customer)) TakeSeat(customer, false);
        }

        /// <summary>빌려준 손님이 자리를 내놓고 나간다.</summary>
        public void Dismiss(Customer customer)
        {
            if (!lent.Remove(customer) || !tickets.ContainsKey(customer)) return;
            passing.Remove(customer);
            Release(customer);
            spawner.SendOut(customer);
        }

        /// <summary>
        /// 카운터에서 표를 산 손님을 그 회차의 관객으로 받는다. 입장 중이면 줄에 서고, 아직이면
        /// <paramref name="wait"/> 옆에서 기다린다. 만석이면 false.
        /// </summary>
        public bool TrySell(ScreeningSession session, Customer customer, Transform wait)
        {
            if (!session.Room.Seats.TryReserve(out var seat)) return false;

            tickets[customer] = new Ticket { Session = session, Seat = seat, Kind = VisitorKind.Legit };
            customer.CancelAwait();
            if (session.Phase == SessionPhase.Scheduled)
            {
                Vector3 spot = wait.position + wait.right * (settings.QueueSpacing * holding.Count);
                holding.Add(customer);
                customer.WalkTo(spot, wait.rotation, () => { });
            }
            else
            {
                line.Add(customer);
                MoveToSlot(line.Count - 1);
            }
            return true;
        }

        /// <summary>이 회차의 손님이 오기 시작한다.</summary>
        public void Open(ScreeningSession session)
        {
            bool scripted = Script != null && session.Movie.Rating == MovieRating.Adult;
            // 평판이 높을수록 관객이 많다. 좌석이 모자라면 남는 손님은 오지 않는다.
            int count = scripted
                ? Script.Count
                : Mathf.Max(1, Mathf.RoundToInt(settings.NextCustomerCount() * ReputationManager.Instance.InflowMultiplier));
            scriptIndex = 0;
            arrivals.Add(new Arrivals
            {
                Session = session,
                Left = count,
                Next = session.Clock,
                Interval = Mathf.Max(0f, settings.LastArrivalAfter - session.Clock) / Mathf.Max(1, count),
            });
            admitting.Add(session);

            // 미리 표를 산 손님이 먼저 줄에 선다.
            for (int i = 0; i < holding.Count; i++)
            {
                if (tickets[holding[i]].Session != session) continue;
                line.Add(holding[i]);
                MoveToSlot(line.Count - 1);
                holding.RemoveAt(i--);
            }
        }

        /// <summary>상영이 끝났다. 앉은 손님은 일어나 나가고, 아직 못 앉은 손님도 돌아간다.</summary>
        public void Close(ScreeningSession session)
        {
            arrivals.RemoveAll(a => a.Session == session);
            admitting.Remove(session);

            closing.Clear();
            foreach (var pair in tickets)
                if (pair.Value.Session == session) closing.Add(pair.Key);

            foreach (var customer in closing)
            {
                if (lent.Remove(customer))
                {
                    passing.Remove(customer);
                    Recalled?.Invoke(customer);
                }
                if (customer.State == CustomerState.Seated)
                {
                    Leave(customer);
                    continue;
                }

                EndCheck(customer);
                passing.Remove(customer);
                line.Remove(customer);
                holding.Remove(customer);
                Release(customer);
                spawner.SendOut(customer);
            }
            for (int i = 0; i < line.Count; i++) MoveToSlot(i);
        }

        /// <summary>이 회차의 손님이 아직 남아 있는지.</summary>
        public bool Has(ScreeningSession session)
        {
            foreach (var ticket in tickets.Values)
                if (ticket.Session == session) return true;
            return false;
        }

        /// <summary>다음 날 준비. 손님 자체는 CustomerSpawner가 거둔다.</summary>
        public void Clear()
        {
            foreach (var ticket in tickets.Values) ticket.Session.Room.Seats.Clear();
            arrivals.Clear();
            admitting.Clear();
            line.Clear();
            tickets.Clear();
            passing.Clear();
            lent.Clear();
            holding.Clear();
            checking = null;
            minigame.Hide();
        }

        private void Update()
        {
            TickArrivals();
            TickLine();

            admitting.RemoveAll(s => s.Clock >= settings.CloseAfter);
            IsGateOpen = checking != null || AnyGateTime();
            gate.BlocksFrontAgents = !IsGateOpen && passing.Count == 0;
        }

        private void TickArrivals()
        {
            for (int i = arrivals.Count - 1; i >= 0; i--)
            {
                var batch = arrivals[i];
                // 도착 시각은 모두 LastArrivalAfter 앞이다. 시계가 건너뛰었거나 늦게 열린 회차는 남은 손님이 한꺼번에 온다.
                while (batch.Left > 0 && batch.Session.Clock >= batch.Next)
                {
                    batch.Left--;
                    batch.Next += batch.Interval;
                    Arrive(batch.Session);
                }
                if (batch.Left == 0) arrivals.RemoveAt(i);
            }
        }

        private void Arrive(ScreeningSession session)
        {
            if (!session.Room.Seats.TryReserve(out var seat)) return;

            var customer = spawner.Rent();
            var kind = session.Movie.Rating != MovieRating.Adult ? VisitorKind.Legit
                : Script != null ? Script[scriptIndex++ % Script.Count] : ageSettings.NextKind();
            tickets[customer] = new Ticket { Session = session, Seat = seat, Kind = kind };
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

        private bool IsGateTime(ScreeningSession session) => session.Clock >= -settings.OpenBefore;

        // 열어 둘 시간인 회차가 있거나, 줄에 입장할 수 있는 손님이 남았는지.
        private bool AnyGateTime()
        {
            foreach (var session in admitting)
                if (IsGateTime(session)) return true;
            foreach (var customer in line)
                if (IsGateTime(tickets[customer].Session)) return true;
            return false;
        }

        private void TickLine()
        {
            untilRelease -= Time.deltaTime;

            // 검표 중에 직원이 자리를 비우면 그 손님은 그냥 들어간다.
            if (checking != null && Script == null && !checkpoint.StaffPresent) Admit(checking);
            if (checking != null || untilRelease > 0f) return;

            // 입장 시각이 된 회차의 손님 가운데 가장 앞사람.
            int next = 0;
            while (next < line.Count && !IsGateTime(tickets[line[next]].Session)) next++;
            if (next == line.Count || !line[next].Settled) return;

            var customer = line[next];
            if (Script != null && tickets[customer].Session.Movie.Rating == MovieRating.Adult && !checkpoint.StaffPresent) return;
            line.RemoveAt(next);
            for (int i = next; i < line.Count; i++) MoveToSlot(i);

            var session = tickets[customer].Session;
            if (session.Movie.Rating != MovieRating.Adult || !checkpoint.StaffPresent)
            {
                Admit(customer);
                return;
            }

            checking = customer;
            var point = checkpoint.CustomerPoint;
            customer.WalkTo(point.position, point.rotation,
                () => customer.AwaitCheck("신분증 확인", () => Inspect(customer)));
        }

        private void Inspect(Customer customer)
        {
            var ticket = tickets[customer];
            if (DebugKind.HasValue)
            {
                ticket.Kind = DebugKind.Value;
                tickets[customer] = ticket;
            }
            string seat = ticket.Session.Room.Seats.LabelOf(ticket.Seat);
            minigame.Show(ticket.Session, ticket.Kind, seat, customer.Appearance, pass =>
            {
                // 걸러야 할 손님을 잡아내면 평판이 오른다.
                if (!pass && !AgeCheckMinigame.IsValid(ticket.Kind))
                    settlement.RecordIncident(IncidentType.AgeCheck, true, ageSettings.CaughtStars);
                if (pass) Admit(customer);
                else Refuse(customer);
            }, Script == null ? null : pass => pass == AgeCheckMinigame.IsValid(ticket.Kind) ? null : ScriptHint?.Invoke(ticket.Kind));
        }

        // 검표를 거절당한 손님은 좌석을 내놓고 돌아간다.
        private void Refuse(Customer customer)
        {
            EndCheck(customer);
            Release(customer);
            spawner.SendOut(customer);
        }

        private void EndCheck(Customer customer)
        {
            if (checking == customer)
            {
                checking = null;
                minigame.Hide();
            }
            customer.CancelAwait();
        }

        private void Admit(Customer customer)
        {
            EndCheck(customer);
            var ticket = tickets[customer];
            bool valid = AgeCheckMinigame.IsValid(ticket.Kind);
            if (!valid) settlement.RecordIncident(IncidentType.AgeCheck, false);
            // 간격은 검표 없이 들여보낼 때만 둔다. 직원이 검표했으면 다음 손님을 바로 부른다.
            bool checkedByStaff = ticket.Session.Movie.Rating == MovieRating.Adult && checkpoint.StaffPresent;
            untilRelease = checkedByStaff ? 0f : settings.ReleaseSeconds;
            passing.Add(customer);
            Admitted?.Invoke(ticket.Session, valid);
            customer.WalkTo(gatePassPoint.position, gatePassPoint.rotation, () =>
            {
                passing.Remove(customer);
                TakeSeat(customer, true);
            });
        }

        // 자리를 비웠다 돌아오는 손님은 처음 앉는 것이 아니므로 알리지 않는다.
        private void TakeSeat(Customer customer, bool arriving)
        {
            var ticket = tickets[customer];
            var seat = ticket.Seat.transform;
            Vector3 wrist = settings.ArmRestWrist;
            // 의자 크기를 바꿔도 수치가 m 그대로이게 스케일을 뺀다.
            customer.Sit(seat.position + seat.forward * settings.StandDistance, seat.position + seat.rotation * settings.SitOffset,
                seat.rotation, seat.position + seat.rotation * new Vector3(-wrist.x, wrist.y, wrist.z),
                seat.position + seat.rotation * wrist, settings.SitSlideSeconds, () =>
                {
                    passing.Remove(customer);
                    if (arriving) Seated?.Invoke(ticket.Session, ticket.Seat);
                });
        }

        private void Leave(Customer customer)
        {
            var ticket = tickets[customer];
            var seat = ticket.Seat.transform;
            customer.StandUp(seat.position + seat.forward * settings.StandDistance, settings.SitSlideSeconds, () =>
            {
                Release(customer);
                Vacated?.Invoke(ticket.Session, ticket.Seat);
                spawner.SendOut(customer);
            });
        }

        private void Release(Customer customer)
        {
            var ticket = tickets[customer];
            ticket.Session.Room.Seats.Release(ticket.Seat);
            tickets.Remove(customer);
        }
    }
}
