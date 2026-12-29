using System;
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

    /// <summary>
    /// 진상 손님이 오는 때부터 떠날 때까지를 맡고, 한 명마다 결과를 한 번 정산(<see cref="SettlementManager"/>)에 남긴다.
    /// 난동을 부리는 동안 주문 손님의 인내심이 빨리 준다. 한 번에 한 명만 온다.
    /// </summary>
    public class RudeCustomerManager : MonoBehaviour
    {
        [SerializeField] private IncidentSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private OrderManager orders;
        [SerializeField] private CustomerSpawner spawner;
        [Tooltip("난동을 부리는 자리와 바라보는 방향")]
        [SerializeField] private Transform rantPoint;
        [Tooltip("드러눕는 자리와 바라보는 방향. 머리는 반대쪽으로 간다. 주방에서 카운터 너머로 보이는 곳이어야 한다")]
        [SerializeField] private Transform lieDownPoint;
        [SerializeField] private KitchenRoute kitchen;
        [SerializeField] private PlayerController player;
        [SerializeField] private RudeCustomerData[] kinds;

        private float nextCheck;
        // 지금 와 있는 손님. 없으면 null.
        private Customer customer;
        private float rantLeft;
        // 드러누우러 물러났거나 이미 누웠다.
        private bool lyingDown;
        private float sayIn;
        private string lastLine;
        // 매니저가 말을 걸어 난동 시간이 멈췄다.
        private bool talking;

        /// <summary>지금 와 있는 진상의 종류. 없으면 null.</summary>
        public RudeCustomerData Current { get; private set; }

        /// <summary>자리에 도착해 난동을 부리는 중인지.</summary>
        public bool IsRanting { get; private set; }

        /// <summary>말을 걸 수 있는지. 드러누우러 걷거나 반격하는 중에는 안 된다.</summary>
        public bool CanTalk => IsRanting && customer.State == CustomerState.Ranting;

        /// <summary>난동을 부리는 손님의 위치. 난동 중일 때만 쓴다.</summary>
        public Vector3 Position => customer.transform.position;

        /// <summary>난동이 시작되거나 드러눕거나 끝났을 때.</summary>
        public event Action<RudeCustomerData, RudeVisit> Visited;

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        /// <summary>true면 확률로 오지 않는다(1일차). 디버그로 부르는 것은 된다.</summary>
        public bool RandomSuspended { get; set; }

        private void Update()
        {
            // 튜토리얼 중에는 게임 시간이 멈춰 있으므로 오지 않는다.
            if (gameManager.State != DayState.Open || !timeManager.IsRunning) return;

            TickArrival();
            if (!IsRanting || talking) return;
            rantLeft -= Time.deltaTime * timeManager.Speed;
            if (!lyingDown && Current.LiesDown && rantLeft <= Current.RantSeconds - Current.LieDownAfter) LieDown();
            TickLines();
            if (rantLeft <= 0f) SendAway(false, balance.RudeGaveUpStars, RudeVisit.GaveUp);
        }

        /// <summary>
        /// 난동을 부리는 손님 옆에서 말을 걸 자리. 로비 쪽에서 <paramref name="distance"/>(m)만큼 띄운다.
        /// 주방에 들어가 있으면 카운터 너머 맞은편이다. 난동 중일 때만 쓴다.
        /// </summary>
        public Vector3 SpotBeside(float distance)
        {
            if (Current.EntersKitchen) return new Vector3(Position.x, 0f, rantPoint.position.z);
            // 누워 있으면 카운터 쪽의 발치 옆에 서서, 주방에서 보이는 얼굴을 가리지 않는다.
            if (lyingDown) return lieDownPoint.position + Vector3.back * distance + lieDownPoint.forward * distance;
            return rantPoint.position + Vector3.right * distance;
        }

        /// <summary>매니저가 말을 건다. 끝날 때까지 때릴 수 없고 난동 시간도 줄지 않는다.</summary>
        public Customer BeginTalk(Customer manager)
        {
            talking = true;
            customer.CancelAwait();
            customer.TalkWith(manager);
            return customer;
        }

        /// <summary>매니저가 돌려보낸다. 난동 중이 아니면 false.</summary>
        public bool ResolveByManager()
        {
            if (!IsRanting) return false;
            SendAway(true, balance.RudeSentAwayStars, RudeVisit.SentAway);
            return true;
        }

        /// <summary>디버그: 그 종류를 바로 부른다. 영업 중이 아니거나 이미 와 있으면 false.</summary>
        public bool DebugCall(int kind)
        {
            if (gameManager.State != DayState.Open || customer != null) return false;
            Bring(kinds[kind]);
            return true;
        }

        /// <summary>디버그: 난동 시간을 바로 끝내 방치한 것으로 만든다. 난동 중이 아니면 false.</summary>
        public bool DebugGiveUp()
        {
            if (!IsRanting) return false;
            rantLeft = 0f;
            return true;
        }

        private void TickArrival()
        {
            if (timeManager.GameMinutes < nextCheck) return;

            nextCheck += settings.RudeCheckInterval;
            if (customer != null || timeManager.GameMinutes > timeManager.CloseMinutes - settings.LastRudeBeforeClose) return;
            if (!RandomSuspended && Random.value < balance.RudeCustomerChance) Bring(Pick());
        }

        private RudeCustomerData Pick()
        {
            float total = 0f;
            foreach (var kind in kinds) total += kind.Weight;
            float roll = Random.value * total;
            foreach (var kind in kinds)
            {
                if (roll < kind.Weight) return kind;
                roll -= kind.Weight;
            }
            return kinds[^1];
        }

        private void Bring(RudeCustomerData kind)
        {
            Current = kind;
            customer = spawner.Rent(kind.MaleOnly);
            if (kind.WalkClip != null) customer.SetGait(kind.WalkClip, kind.WalkSpeed, kind.WalkPlaybackSpeed);
            if (kind.EntersKitchen) customer.Intrude(kitchen, kind, StartRant);
            else customer.Rant(rantPoint.position, rantPoint.rotation, kind.Rants, kind.RantPause, StartRant);
        }

        private void StartRant()
        {
            IsRanting = true;
            rantLeft = Current.RantSeconds;
            sayIn = 0f;
            orders.PatienceRate = balance.RudePatienceRate;
            AwaitPunch();
            spawner.DrawEyes(customer);
            Visited?.Invoke(Current, Current.EntersKitchen ? RudeVisit.EnteredKitchen : RudeVisit.Started);
        }

        private void AwaitPunch() =>
            customer.Await(InteractKey.Click, "때리기", hands => !hands.HasMainItem, _ => TakePunch());

        private void TickLines()
        {
            sayIn -= Time.deltaTime;
            if (sayIn > 0f || customer.State != CustomerState.Ranting) return;
            Say(lyingDown ? Current.LyingLines : Current.RantLines);
        }

        // 바로 전에 한 말은 되풀이하지 않는다.
        private void Say(string[] lines)
        {
            sayIn = Current.LineSeconds + Random.Range(Current.LinePause.x, Current.LinePause.y);
            if (lines == null || lines.Length == 0) return;
            string line = lines[Random.Range(0, lines.Length)];
            if (line == lastLine && lines.Length > 1) line = lines[(Array.IndexOf(lines, line) + 1) % lines.Length];
            lastLine = line;
            customer.Say(line, Current.LineSeconds);
        }

        private void TakePunch()
        {
            if (Random.value < Current.FightBackChance) FightBack();
            else Punch();
        }

        private void FightBack()
        {
            Say(Current.FightBackLines);
            var attacker = customer;
            attacker.FightBack(Current, player.transform, () =>
            {
                Vector3 to = player.transform.position - attacker.transform.position;
                to.y = 0f;
                if (to.magnitude <= settings.KickReach) player.Stun(attacker.transform.position, settings.KickStunSeconds);
            }, AwaitPunch);
        }

        private void LieDown()
        {
            lyingDown = true;
            customer.CancelAwait();
            customer.Rant(lieDownPoint.position, lieDownPoint.rotation, new[] { Current.LieDown }, Vector2.zero,
                () =>
                {
                    customer.TakeSpace(Current.LieDownRadius);
                    Visited?.Invoke(Current, RudeVisit.LaidDown);
                });
        }

        // 결과는 맞는 순간 정해지고, 쓰러졌다가 일어나면 뛰어서 도망간다.
        private void Punch()
        {
            var victim = customer;
            Say(Current.PunchedLines);
            victim.KnockDown(() => spawner.SendFleeing(victim));
            bool seen = spawner.IsWatched(victim, settings.WitnessDistance);
            Finish(true, seen ? balance.RudeWitnessedStars : balance.RudePunchedStars,
                seen ? RudeVisit.PunchSeen : RudeVisit.Punched);
        }

        private void SendAway(bool resolved, float stars, RudeVisit result)
        {
            Say(Current.LeavingLines);
            Dismiss();
            Finish(resolved, stars, result);
        }

        private void Dismiss()
        {
            customer.CancelAwait();
            spawner.SendOut(customer);
        }

        private void Finish(bool resolved, float stars, RudeVisit result)
        {
            settlement.RecordIncident(IncidentType.RudeCustomer, resolved, stars);
            var kind = Current;
            Clear();
            Visited?.Invoke(kind, result);
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Open)
            {
                nextCheck = timeManager.OpenMinutes + settings.FirstRudeAfterOpen;
                return;
            }
            // 난동 중에 영업이 끝나면 벌점 없이 돌아간다. 다음 날 준비 때는 CustomerSpawner가 치운다.
            if (next == DayState.Settlement && customer != null) Dismiss();
            Clear();
        }

        private void Clear()
        {
            customer = null;
            Current = null;
            IsRanting = false;
            lyingDown = false;
            talking = false;
            orders.PatienceRate = 1f;
        }
    }
}
