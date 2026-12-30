using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 카운터에서 표를 사는 손님 한 명을 맡는다. 원하는 회차를 에둘러 말하고, 플레이어가 <see cref="TicketCounterUI"/>에서
    /// 맞는 표를 고르면 그 회차의 관객이 된다. 결제는 입장할 때 다른 관객과 같이 이뤄진다. 한 번에 한 명만 온다.
    /// </summary>
    public class TicketCustomerManager : MonoBehaviour
    {
        private enum Phase { None, Coming, Waiting }

        private enum Ask { Title, Time, Earliest, Latest, Lunch, Misheard }

        [SerializeField] private TicketSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private EntryQueue entryQueue;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private TicketCounterUI counter;
        [Tooltip("손님이 와서 서는 자리와 바라보는 방향")]
        [SerializeField] private CounterLine counterLine;
        [Tooltip("아직 입장 전인 회차의 표를 산 손님이 기다리는 곳")]
        [SerializeField] private Transform waitPoint;

        // 손님이 올 예정인 상영과 그 시각.
        private readonly Dictionary<ScreeningSession, float> planned = new Dictionary<ScreeningSession, float>();
        private readonly List<ScreeningSession> due = new List<ScreeningSession>();
        private readonly List<ScreeningSession> offers = new List<ScreeningSession>();
        private readonly List<Ask> asks = new List<Ask>();

        private Phase phase;
        private Customer customer;
        private Ask ask;
        private MovieData wantedMovie;
        private int wantedMinute;
        private bool mistaken;
        private float patienceLeft;
        private float repeatIn;

        /// <summary>켜면 저절로 오지 않는다(튜토리얼).</summary>
        public bool RandomSuspended { get; set; }

        private void OnEnable()
        {
            screening.OnScreeningStarted += HandleStarted;
            gameManager.OnStateChanged += HandleState;
        }

        private void OnDisable()
        {
            screening.OnScreeningStarted -= HandleStarted;
            gameManager.OnStateChanged -= HandleState;
        }

        private void Update()
        {
            TickPlans();

            if (phase == Phase.Coming && customer.State == CustomerState.Waiting && counterLine.IsFront(customer)) Arrive();
            else if (phase == Phase.Waiting) TickWaiting();
        }

        /// <summary>디버그: 살 수 있는 표가 있으면 바로 한 명을 부른다. 없거나 이미 있으면 false.</summary>
        public bool DebugCall()
        {
            if (phase != Phase.None || gameManager.State != DayState.Open) return false;
            return Begin();
        }

        private void HandleStarted(ScreeningSession started)
        {
            if (RandomSuspended || Random.value >= balance.TicketCustomerChance) return;
            planned[started] = Random.Range(settings.VisitWindow.x, settings.VisitWindow.y);
        }

        private void TickPlans()
        {
            foreach (var plan in planned)
                if (plan.Key.Clock >= plan.Value) due.Add(plan.Key);
            foreach (var next in due)
            {
                planned.Remove(next);
                if (phase == Phase.None && gameManager.State == DayState.Open) Begin();
            }
            due.Clear();
        }

        private bool Begin()
        {
            CollectOffers();
            if (offers.Count == 0) return false;

            ChooseRequest();
            phase = Phase.Coming;
            mistaken = false;
            patienceLeft = settings.PatienceSeconds;
            customer = spawner.Rent();
            counterLine.Join(customer, () => patienceLeft / settings.PatienceSeconds);
            return true;
        }

        // 아직 시작하지 않았고 자리가 남은, 청불이 아닌 회차. 시작 순.
        private void CollectOffers()
        {
            offers.Clear();
            foreach (var session in screening.Sessions)
            {
                if (session.Phase != SessionPhase.Scheduled && session.Phase != SessionPhase.Entrance) continue;
                if (session.Clock >= 0f || session.Movie.Rating == MovieRating.Adult) continue;
                offers.Add(session);
            }
            offers.Sort((a, b) => StartOf(a).CompareTo(StartOf(b)));
        }

        /// <summary>그 회차의 상영 시작 시각(자정부터 게임 분).</summary>
        public int StartOf(ScreeningSession session) => Mathf.RoundToInt((timeManager.GameMinutes - session.Clock) / 5f) * 5;

        private void ChooseRequest()
        {
            var picked = offers[Random.Range(0, offers.Count)];
            wantedMovie = picked.Movie;
            wantedMinute = StartOf(picked);

            asks.Clear();
            asks.Add(Ask.Title);
            asks.Add(Ask.Time);
            if (offers.Count > 1)
            {
                asks.Add(Ask.Earliest);
                asks.Add(Ask.Latest);
            }
            if (offers.Exists(IsLunch)) asks.Add(Ask.Lunch);
            if (settings.MisheardLine(wantedMovie) != null) asks.Add(Ask.Misheard);
            ask = asks[Random.Range(0, asks.Count)];
        }

        private bool IsLunch(ScreeningSession session)
        {
            int start = StartOf(session);
            return start >= settings.LunchWindow.x && start <= settings.LunchWindow.y;
        }

        // 지금 살 수 있는 회차 가운데 손님이 말한 것에 맞는지.
        private bool Matches(ScreeningSession session)
        {
            switch (ask)
            {
                case Ask.Time: return StartOf(session) == wantedMinute;
                case Ask.Earliest: return StartOf(session) == StartOf(offers[0]);
                case Ask.Latest: return StartOf(session) == StartOf(offers[offers.Count - 1]);
                case Ask.Lunch: return IsLunch(session);
                default: return session.Movie == wantedMovie;
            }
        }

        private string Line()
        {
            switch (ask)
            {
                case Ask.Title: return settings.TitleLine(wantedMovie.Title);
                case Ask.Time: return settings.TimeLine(wantedMinute);
                case Ask.Earliest: return settings.EarliestLine;
                case Ask.Latest: return settings.LatestLine;
                case Ask.Lunch: return settings.LunchLine;
                default: return settings.MisheardLine(wantedMovie);
            }
        }

        private void Arrive()
        {
            phase = Phase.Waiting;
            customer.Request.Show(settings.Icon);
            AwaitSale();
            SayRequest();
        }

        private void AwaitSale() => customer.Await(InteractKey.F, settings.Prompt, null, _ => OpenCounter());

        private void SayRequest()
        {
            repeatIn = settings.RepeatSeconds;
            customer.Say(Line(), settings.LineSeconds);
        }

        private void OpenCounter()
        {
            CollectOffers();
            counter.Show(offers, StartOf, customer, Pick, AwaitSale);
            SayRequest();
        }

        private void TickWaiting()
        {
            if (!timeManager.IsRunning && !counter.IsOpen) return;

            patienceLeft -= Time.deltaTime;
            customer.Request.SetPatience(patienceLeft / settings.PatienceSeconds);
            repeatIn -= Time.deltaTime;
            if (repeatIn <= 0f) SayRequest();
            if (patienceLeft <= 0f)
            {
                GiveUp(true);
                return;
            }

            // 말한 회차가 그사이 시작해 버리면 살 것이 없어진다.
            CollectOffers();
            if (!offers.Exists(Matches)) GiveUp(false);
            else if (counter.IsOpen) counter.Refresh(offers, StartOf);
        }

        // 고른 표. 맞으면 true(화면이 도장을 찍고 닫는다).
        private bool Pick(ScreeningSession session)
        {
            if (phase != Phase.Waiting) return false;

            CollectOffers();
            if (!offers.Contains(session) || !Matches(session) || !entryQueue.TrySell(session, customer, waitPoint))
            {
                mistaken = true;
                patienceLeft -= settings.PatienceSeconds * settings.WrongPickPenalty;
                repeatIn = settings.RepeatSeconds;
                customer.Say(settings.WrongLine, settings.LineSeconds);
                return false;
            }

            settlement.RecordIncident(IncidentType.TicketSale, true, mistaken ? 0f : balance.TicketSoldStars);
            var sold = customer;
            Forget();
            sold.Request.Hide();
            sold.Say(settings.SoldLine, settings.LineSeconds);
            sold.ShowResult(true);
            return true;
        }

        private void GiveUp(bool blamed)
        {
            if (blamed) settlement.RecordIncident(IncidentType.TicketSale, false, balance.TicketGaveUpStars);
            var leaving = customer;
            Forget();
            counter.Hide();
            leaving.CancelAwait();
            spawner.SendOut(leaving);
            leaving.Say(settings.GiveUpLine, settings.LineSeconds);
            leaving.Farewell(false);
            if (blamed) leaving.ShowResult(false);
        }

        private void Forget()
        {
            phase = Phase.None;
            customer = null;
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Open) return;
            // 다음 날 준비 때는 CustomerSpawner가 손님을 거둔다.
            if (next == DayState.Prep) planned.Clear();
            if (phase == Phase.None) return;

            if (next == DayState.Prep)
            {
                counter.Hide();
                Forget();
            }
            else GiveUp(false);
        }
    }
}
