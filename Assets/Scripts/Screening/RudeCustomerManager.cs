using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Orders;
using CinemaRush.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    public enum RudeVisit
    {
        /// <summary>카운터에 와서 난동을 부리기 시작했다.</summary>
        Started,
        /// <summary>카운터를 넘어 주방에 들어와 난동을 부리기 시작했다.</summary>
        EnteredKitchen,
        /// <summary>물러나 바닥에 드러누웠다. 이제 때릴 수 없다.</summary>
        LaidDown,
        /// <summary>매니저가 돌려보냈다.</summary>
        SentAway,
        /// <summary>아무도 못 볼 때 맞고 도망갔다.</summary>
        Punched,
        /// <summary>맞고 도망갔지만 다른 손님이 보았다.</summary>
        PunchSeen,
        /// <summary>아무도 말리지 않아 실컷 떠들고 떠났다.</summary>
        GaveUp,
    }

    /// <summary>와 있는 진상 한 명의 상태. 바꾸는 것은 <see cref="RudeCustomerManager"/>뿐이다.</summary>
    public class RudeVisitor
    {
        internal RudeVisitor(RudeCustomerData kind, Customer customer, int slot)
        {
            Kind = kind;
            Customer = customer;
            Slot = slot;
        }

        public RudeCustomerData Kind { get; }
        internal Customer Customer { get; }
        /// <summary>카운터 앞에서 차지한 자리. 자리를 쓰지 않으면 음수.</summary>
        internal int Slot { get; set; }
        /// <summary>자리에 도착해 난동을 부리는 중인지.</summary>
        public bool IsRanting { get; internal set; }
        /// <summary>말을 걸 수 있는지. 드러누우러 걷거나 반격하는 중에는 안 된다.</summary>
        public bool CanTalk => IsRanting && Customer.State == CustomerState.Ranting;
        /// <summary>손님의 위치. 난동 중일 때만 쓴다.</summary>
        public Vector3 Position => Customer.transform.position;

        internal float RantLeft;
        internal float SayIn;
        internal string LastLine;
        internal bool LyingDown;
        // 매니저가 말을 걸어 난동 시간이 멈췄다.
        internal bool Talking;
    }

    /// <summary>
    /// 진상 손님이 오는 때부터 떠날 때까지를 맡고, 한 명마다 결과를 한 번 정산(<see cref="SettlementManager"/>)에 남긴다.
    /// 진상은 확률로 찾아오거나, 주문을 기다리다 인내심이 다한 손님이 바뀌어 생긴다. 종류마다 한 명씩 함께 올 수 있다.
    /// 누구든 난동을 부리는 동안 주문 손님의 인내심이 빨리 준다(겹치지 않는다).
    /// </summary>
    public class RudeCustomerManager : MonoBehaviour
    {
        // 카운터 앞 자리의 순서. 첫 자리가 차 있으면 옆자리를 쓴다. rantPoint의 오른쪽을 +로 하는 칸 수.
        private static readonly int[] SlotOffsets = { 0, -1, 1, -2 };

        [SerializeField] private IncidentSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private OrderManager orders;
        [SerializeField] private CustomerSpawner spawner;
        [Tooltip("난동을 부리는 첫 자리와 바라보는 방향")]
        [SerializeField] private Transform rantPoint;
        [Tooltip("드러눕는 자리와 바라보는 방향. 머리는 반대쪽으로 간다. 주방에서 카운터 너머로 보이는 곳이어야 한다")]
        [SerializeField] private Transform lieDownPoint;
        [SerializeField] private KitchenRoute kitchen;
        [SerializeField] private PlayerController player;
        [SerializeField] private RudeCustomerData[] kinds;

        private float nextCheck;
        // 지금 와 있는 진상. 온 순서대로다.
        private readonly List<RudeVisitor> visitors = new List<RudeVisitor>();

        /// <summary>난동을 부리는 진상이 한 명이라도 있는지.</summary>
        public bool IsRanting => Next != null;

        /// <summary>난동 중인 진상 가운데 가장 먼저 온 사람. 없으면 null.</summary>
        public RudeVisitor Next => visitors.Find(visitor => visitor.IsRanting);

        /// <summary>난동이 시작되거나 드러눕거나 끝났을 때.</summary>
        public event Action<RudeCustomerData, RudeVisit> Visited;

        private void OnEnable()
        {
            gameManager.OnStateChanged += HandleState;
            orders.OnOrderExpired += HandleExpired;
        }

        private void OnDisable()
        {
            gameManager.OnStateChanged -= HandleState;
            orders.OnOrderExpired -= HandleExpired;
        }

        /// <summary>true면 확률로 오지 않고, 놓친 주문의 손님도 바뀌지 않는다(1일차). 디버그로 부르는 것은 된다.</summary>
        public bool RandomSuspended { get; set; }

        private void Update()
        {
            // 튜토리얼 중에는 게임 시간이 멈춰 있으므로 오지 않는다.
            if (gameManager.State != DayState.Open || !timeManager.IsRunning) return;

            TickArrival();
            // 뒤에서부터 돌아야 도중에 떠나도 건너뛰지 않는다.
            for (int i = visitors.Count - 1; i >= 0; i--) Tick(visitors[i]);
        }

        private void Tick(RudeVisitor visitor)
        {
            if (!visitor.IsRanting || visitor.Talking) return;
            var kind = visitor.Kind;
            visitor.RantLeft -= Time.deltaTime * timeManager.Speed;
            if (!visitor.LyingDown && kind.LiesDown && visitor.RantLeft <= kind.RantSeconds - kind.LieDownAfter) LieDown(visitor);
            TickLines(visitor);
            if (visitor.RantLeft <= 0f) SendAway(visitor, false, balance.RudeGaveUpStars, RudeVisit.GaveUp);
        }

        /// <summary>
        /// 난동을 부리는 손님 옆에서 말을 걸 자리. 로비 쪽에서 <paramref name="distance"/>(m)만큼 띄운다.
        /// 주방에 들어가 있으면 카운터 너머 맞은편이다. 옆에 다른 진상이 있으면 반대편이나 뒤에 선다.
        /// </summary>
        public Vector3 SpotBeside(RudeVisitor visitor, float distance)
        {
            if (visitor.Kind.EntersKitchen) return new Vector3(visitor.Position.x, 0f, rantPoint.position.z);
            // 누워 있으면 카운터 쪽의 발치 옆에 서서, 주방에서 보이는 얼굴을 가리지 않는다.
            if (visitor.LyingDown) return lieDownPoint.position + Vector3.back * distance + lieDownPoint.forward * distance;

            Vector3 spot = SlotPosition(visitor.Slot);
            Vector3 beside = spot + Vector3.right * distance;
            if (!Occupied(visitor, beside)) return beside;
            beside = spot + Vector3.left * distance;
            return Occupied(visitor, beside) ? spot - rantPoint.forward * distance : beside;
        }

        private bool Occupied(RudeVisitor except, Vector3 point)
        {
            float near = settings.RudeSpotSpacing * 0.5f;
            foreach (var other in visitors)
                if (other != except && other.Slot >= 0 && (SlotPosition(other.Slot) - point).sqrMagnitude < near * near)
                    return true;
            return false;
        }

        private Vector3 SlotPosition(int slot) =>
            rantPoint.position + rantPoint.right * (SlotOffsets[slot % SlotOffsets.Length] * settings.RudeSpotSpacing);

        private int FreeSlot()
        {
            int slot = 0;
            while (visitors.Exists(visitor => visitor.Slot == slot)) slot++;
            return slot;
        }

        /// <summary>매니저가 말을 건다. 끝날 때까지 때릴 수 없고 난동 시간도 줄지 않는다.</summary>
        public Customer BeginTalk(RudeVisitor visitor, Customer manager)
        {
            visitor.Talking = true;
            visitor.Customer.CancelAwait();
            visitor.Customer.TalkWith(manager);
            return visitor.Customer;
        }

        /// <summary>매니저가 돌려보낸다. 난동 중이 아니면 false.</summary>
        public bool ResolveByManager(RudeVisitor visitor)
        {
            if (!visitor.IsRanting) return false;
            SendAway(visitor, true, balance.RudeSentAwayStars, RudeVisit.SentAway);
            return true;
        }

        /// <summary>디버그: 그 종류를 바로 부른다. 영업 중이 아니거나, 이미 와 있거나, 더 올 수 없으면 false.</summary>
        public bool DebugCall(int kind)
        {
            if (gameManager.State != DayState.Open || !HasRoom || IsPresent(kinds[kind])) return false;
            Bring(kinds[kind], spawner.Rent(kinds[kind].MaleOnly));
            return true;
        }

        /// <summary>디버그: 난동 시간을 바로 끝내 방치한 것으로 만든다. 난동 중이 아니면 false.</summary>
        public bool DebugGiveUp()
        {
            bool any = false;
            foreach (var visitor in visitors)
            {
                if (!visitor.IsRanting) continue;
                visitor.RantLeft = 0f;
                any = true;
            }
            return any;
        }

        private bool HasRoom => visitors.Count < balance.MaxRudeCustomers;

        private bool IsPresent(RudeCustomerData kind) => visitors.Exists(visitor => visitor.Kind == kind);

        private void TickArrival()
        {
            if (timeManager.GameMinutes < nextCheck) return;

            nextCheck += settings.RudeCheckInterval;
            if (!HasRoom || timeManager.GameMinutes > timeManager.CloseMinutes - settings.LastRudeBeforeClose) return;
            if (RandomSuspended || Random.value >= balance.RudeCustomerChance) return;
            var kind = Pick(null);
            if (kind != null) Bring(kind, spawner.Rent(kind.MaleOnly));
        }

        // 놓친 주문의 손님이 나가지 않고 진상이 된다. 빈 종류가 없으면 그냥 떠난다.
        private void HandleExpired(Order order)
        {
            if (gameManager.State != DayState.Open || RandomSuspended || !HasRoom) return;
            var waiting = spawner.Expiring(order);
            if (waiting == null) return;
            var kind = Pick(waiting);
            if (kind != null) Bring(kind, spawner.Reclaim(order));
        }

        // 와 있지 않은 종류에서 비중대로 고른다. 손님이 정해져 있으면 그 겉모습이 할 수 있는 종류만. 없으면 null.
        private RudeCustomerData Pick(Customer who)
        {
            bool Eligible(RudeCustomerData kind) =>
                !IsPresent(kind) && (who == null || !kind.MaleOnly || !who.Appearance.Female);

            float total = 0f;
            foreach (var kind in kinds)
                if (Eligible(kind)) total += kind.Weight;
            if (total <= 0f) return null;

            float roll = Random.value * total;
            RudeCustomerData last = null;
            foreach (var kind in kinds)
            {
                if (!Eligible(kind) || kind.Weight <= 0f) continue;
                if (roll < kind.Weight) return kind;
                roll -= kind.Weight;
                last = kind;
            }
            return last;
        }

        private void Bring(RudeCustomerData kind, Customer customer)
        {
            var visitor = new RudeVisitor(kind, customer, kind.EntersKitchen ? -1 : FreeSlot());
            visitors.Add(visitor);
            if (kind.WalkClip != null) customer.SetGait(kind.WalkClip, kind.WalkSpeed, kind.WalkPlaybackSpeed);
            if (kind.EntersKitchen) customer.Intrude(kitchen, kind, () => StartRant(visitor));
            else customer.Rant(SlotPosition(visitor.Slot), rantPoint.rotation, kind.Rants, kind.RantPause, () => StartRant(visitor));
        }

        private void StartRant(RudeVisitor visitor)
        {
            // 걸어오는 사이에 영업이 끝나 돌려보냈다.
            if (!visitors.Contains(visitor)) return;
            visitor.IsRanting = true;
            visitor.RantLeft = visitor.Kind.RantSeconds;
            visitor.SayIn = 0f;
            ApplyPatienceRate();
            AwaitPunch(visitor);
            spawner.DrawEyes(visitor.Customer);
            Visited?.Invoke(visitor.Kind, visitor.Kind.EntersKitchen ? RudeVisit.EnteredKitchen : RudeVisit.Started);
        }

        private void AwaitPunch(RudeVisitor visitor) =>
            visitor.Customer.Await(InteractKey.Click, "때리기", hands => !hands.HasMainItem, _ => TakePunch(visitor));

        private void TickLines(RudeVisitor visitor)
        {
            visitor.SayIn -= Time.deltaTime;
            if (visitor.SayIn > 0f || visitor.Customer.State != CustomerState.Ranting) return;
            Say(visitor, visitor.LyingDown ? visitor.Kind.LyingLines : visitor.Kind.RantLines);
        }

        // 바로 전에 한 말은 되풀이하지 않는다.
        private void Say(RudeVisitor visitor, string[] lines)
        {
            var kind = visitor.Kind;
            visitor.SayIn = kind.LineSeconds + Random.Range(kind.LinePause.x, kind.LinePause.y);
            if (lines == null || lines.Length == 0) return;
            string line = lines[Random.Range(0, lines.Length)];
            if (line == visitor.LastLine && lines.Length > 1) line = lines[(Array.IndexOf(lines, line) + 1) % lines.Length];
            visitor.LastLine = line;
            visitor.Customer.Say(line, kind.LineSeconds);
        }

        private void TakePunch(RudeVisitor visitor)
        {
            if (Random.value < visitor.Kind.FightBackChance) FightBack(visitor);
            else Punch(visitor);
        }

        private void FightBack(RudeVisitor visitor)
        {
            Say(visitor, visitor.Kind.FightBackLines);
            var attacker = visitor.Customer;
            attacker.FightBack(visitor.Kind, player.transform, () =>
            {
                Vector3 to = player.transform.position - attacker.transform.position;
                to.y = 0f;
                if (to.magnitude <= settings.KickReach) player.Stun(attacker.transform.position, settings.KickStunSeconds);
            }, () => AwaitPunch(visitor));
        }

        private void LieDown(RudeVisitor visitor)
        {
            visitor.LyingDown = true;
            // 자리를 비우므로 다음 진상이 쓸 수 있다.
            visitor.Slot = -1;
            var customer = visitor.Customer;
            var kind = visitor.Kind;
            customer.CancelAwait();
            customer.Rant(lieDownPoint.position, lieDownPoint.rotation, new[] { kind.LieDown }, Vector2.zero,
                () =>
                {
                    customer.TakeSpace(kind.LieDownRadius);
                    Visited?.Invoke(kind, RudeVisit.LaidDown);
                });
        }

        // 결과는 맞는 순간 정해지고, 쓰러졌다가 일어나면 뛰어서 도망간다.
        private void Punch(RudeVisitor visitor)
        {
            var victim = visitor.Customer;
            Say(visitor, visitor.Kind.PunchedLines);
            victim.KnockDown(() => spawner.SendFleeing(victim));
            bool seen = spawner.IsWatched(victim, settings.WitnessDistance);
            Finish(visitor, true, seen ? balance.RudeWitnessedStars : balance.RudePunchedStars,
                seen ? RudeVisit.PunchSeen : RudeVisit.Punched);
        }

        private void SendAway(RudeVisitor visitor, bool resolved, float stars, RudeVisit result)
        {
            Say(visitor, visitor.Kind.LeavingLines);
            Dismiss(visitor);
            Finish(visitor, resolved, stars, result);
        }

        private void Dismiss(RudeVisitor visitor)
        {
            visitor.Customer.CancelAwait();
            spawner.SendOut(visitor.Customer);
        }

        private void Finish(RudeVisitor visitor, bool resolved, float stars, RudeVisit result)
        {
            settlement.RecordIncident(IncidentType.RudeCustomer, resolved, stars);
            visitor.IsRanting = false;
            visitors.Remove(visitor);
            ApplyPatienceRate();
            // 남은 진상이 있으면 구경꾼은 그쪽을 본다.
            if (Next is { } other) spawner.DrawEyes(other.Customer);
            Visited?.Invoke(visitor.Kind, result);
        }

        private void ApplyPatienceRate() => orders.PatienceRate = IsRanting ? balance.RudePatienceRate : 1f;

        private void HandleState(DayState next)
        {
            if (next == DayState.Open)
            {
                nextCheck = timeManager.OpenMinutes + settings.FirstRudeAfterOpen;
                return;
            }
            // 난동 중에 영업이 끝나면 벌점 없이 돌아간다. 다음 날 준비 때는 CustomerSpawner가 치운다.
            if (next == DayState.Closing)
                foreach (var visitor in visitors) Dismiss(visitor);
            foreach (var visitor in visitors) visitor.IsRanting = false;
            visitors.Clear();
            orders.PatienceRate = 1f;
        }
    }
}
