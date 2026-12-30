using System.Collections;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 상영 중에 길을 잃은 손님 한 명을 맡는다. 앉아 있던 손님이 카운터로 찾아오고, 플레이어가 상영관이나 화장실
    /// 입구까지 데려가 <see cref="EntranceDoor"/>을 조준해 [E]를 누른다. 결과는 정산(<see cref="SettlementManager"/>)에 남긴다.
    /// 한 번에 한 명만 온다.
    /// </summary>
    public class LostCustomerManager : MonoBehaviour
    {
        /// <summary>상영관이 아니라 화장실을 찾는다는 뜻의 관 번호.</summary>
        public const int Restroom = -1;

        private enum Phase
        {
            None,
            /// <summary>자리에서 일어나 카운터로 온다.</summary>
            Coming,
            /// <summary>카운터에서 기다린다.</summary>
            Asking,
            /// <summary>플레이어를 따라온다.</summary>
            Following,
            /// <summary>화장실 문 앞으로 간다.</summary>
            EnteringRestroom,
            /// <summary>화장실 문을 지나 머물다가 나온다.</summary>
            InRestroom,
        }

        [SerializeField] private IncidentSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private EntryQueue entryQueue;
        [Tooltip("따라갈 플레이어")]
        [SerializeField] private Transform player;
        [Tooltip("손님이 와서 서는 자리와 바라보는 방향")]
        [SerializeField] private Transform counterPoint;
        [Tooltip("플레이어가 주방에 있는 동안 손님이 먼저 가서 기다리는 곳(주방 출입문의 로비 쪽)")]
        [SerializeField] private Transform meetPoint;

        // 길을 잃을 예정인 회차와 그 시각.
        private readonly Dictionary<ScreeningSession, float> planned = new Dictionary<ScreeningSession, float>();
        private readonly List<ScreeningSession> due = new List<ScreeningSession>();
        private Phase phase;
        private Customer customer;
        private ScreeningSession session;
        // 찾는 곳. 관 순번(0부터) 또는 Restroom.
        private int wanted;
        private bool mistaken;
        private float patienceLeft;
        private float repeatIn;
        // 화장실에 드나드는 중일 때의 진행, 문, 문 앞자리.
        private Coroutine visit;
        private CabinetDoors restroomDoor;
        private Vector3 restroomFront;

        /// <summary>true면 확률로 오지 않는다(1일차, 튜토리얼).</summary>
        public bool RandomSuspended { get; set; }

        private void OnEnable()
        {
            screening.OnScreeningStarted += HandleStarted;
            screening.OnScreeningEnded += HandleEnded;
            entryQueue.Recalled += HandleRecalled;
            gameManager.OnStateChanged += HandleState;
        }

        private void OnDisable()
        {
            screening.OnScreeningStarted -= HandleStarted;
            screening.OnScreeningEnded -= HandleEnded;
            entryQueue.Recalled -= HandleRecalled;
            gameManager.OnStateChanged -= HandleState;
        }

        private void Update()
        {
            TickPlans();

            if (phase == Phase.Coming && customer.State == CustomerState.Waiting) AskAtCounter();
            else if (phase == Phase.Asking) TickAsking();
            else if (phase == Phase.Following) TickFollowing();
        }

        /// <summary>디버그: 앉은 손님이 있는 상영에서 바로 한 명을 길 잃게 한다. 없거나 이미 있으면 false.</summary>
        public bool DebugCall()
        {
            if (phase != Phase.None) return false;
            foreach (var candidate in screening.Sessions)
                if (candidate.Phase == SessionPhase.Screening && entryQueue.CanLend(candidate))
                    return Begin(candidate);
            return false;
        }

        /// <summary>그 입구의 버튼을 누를 수 있는지. 손님을 데리고 가까이 왔을 때만 참이다.</summary>
        public bool CanArrive(Vector3 entrance)
        {
            if (phase != Phase.Following) return false;
            Vector3 to = customer.transform.position - entrance;
            to.y = 0f;
            return to.sqrMagnitude <= settings.ArriveRadius * settings.ArriveRadius;
        }

        /// <summary>
        /// 입구의 버튼을 눌렀다. <paramref name="room"/>은 관 순번(0부터) 또는 <see cref="Restroom"/>이고,
        /// 화장실이면 <paramref name="front"/>에서 <paramref name="door"/>를 열고 <paramref name="behind"/>로 들어간다.
        /// </summary>
        public void Arrive(int room, Transform front, Transform behind, CabinetDoors door)
        {
            if (phase != Phase.Following) return;

            if (room != wanted)
            {
                mistaken = true;
                settlement.RecordIncidentStars(IncidentType.LostCustomer, balance.LostCustomerWrongStars);
                customer.Say(settings.WrongEntranceLine, settings.LineSeconds);
                repeatIn = settings.LostRepeatSeconds;
                patienceLeft -= settings.LostPatienceSeconds * settings.WrongEntrancePenalty;
                if (patienceLeft <= 0f) GiveUp();
                return;
            }

            settlement.RecordIncident(IncidentType.LostCustomer, true, mistaken ? 0f : balance.LostCustomerGuidedStars);
            customer.StopFollow();
            customer.Request.Hide();
            customer.Say(settings.ArrivedLine, settings.LineSeconds);
            customer.ShowResult(true);

            if (wanted == Restroom)
            {
                phase = Phase.EnteringRestroom;
                restroomDoor = door;
                restroomFront = front.position;
                Vector3 inside = behind.position;
                customer.WalkTo(front.position, front.rotation, () => visit = StartCoroutine(VisitRestroom(inside)));
            }
            else SendBack();
        }

        private void HandleStarted(ScreeningSession started)
        {
            if (!RandomSuspended && timeManager.IsRunning && Random.value < balance.LostCustomerChance)
                planned[started] = settings.PickLostCustomerTime();
        }

        private void HandleEnded(ScreeningSession ended) => planned.Remove(ended);

        private void TickPlans()
        {
            foreach (var plan in planned)
                if (plan.Key.Clock >= plan.Value) due.Add(plan.Key);
            foreach (var next in due)
            {
                planned.Remove(next);
                if (phase == Phase.None) Begin(next);
            }
            due.Clear();
        }

        private bool Begin(ScreeningSession from)
        {
            // 일어서기가 곧바로 끝날 수도 있으므로 상태를 먼저 정한다.
            phase = Phase.Coming;
            session = from;
            wanted = Random.value < settings.RestroomShare ? Restroom : screening.NumberOf(from.Room) - 1;
            mistaken = false;
            patienceLeft = settings.LostPatienceSeconds;
            customer = entryQueue.Lend(from, ComeToCounter);
            if (customer != null) return true;

            phase = Phase.None;
            return false;
        }

        // 대기 손님처럼 서야 카운터 쪽으로 돌아서고 기다리는 몸짓을 한다.
        private void ComeToCounter(Customer stood) =>
            stood.Enter(counterPoint.position, _ => counterPoint.rotation, () => patienceLeft / settings.LostPatienceSeconds);

        private void AskAtCounter()
        {
            phase = Phase.Asking;
            customer.Request.Show(settings.LostIcon);
            customer.Await(InteractKey.F, settings.GuidePrompt, null, _ => StartGuide());
        }

        private void StartGuide()
        {
            phase = Phase.Following;
            // Follow가 응대를 풀면서 말풍선도 끄므로 다시 띄운다.
            customer.Follow(player, settings.FollowSpeed, settings.FollowNear, settings.FollowFar, meetPoint.position);
            customer.Request.Show(settings.LostIcon);
            customer.Request.SetPatience(patienceLeft / settings.LostPatienceSeconds);
            SayWanted();
        }

        private void SayWanted()
        {
            repeatIn = settings.LostRepeatSeconds;
            customer.Say(wanted == Restroom ? settings.LostRestroomLine : settings.LostTheaterLine(session.Movie.Title),
                settings.LineSeconds);
        }

        private void TickAsking()
        {
            if (!timeManager.IsRunning) return;
            Drain();
        }

        private void TickFollowing()
        {
            repeatIn -= Time.deltaTime;
            if (repeatIn <= 0f && !customer.LostLeader) SayWanted();
            if (customer.LostLeader) Drain();
        }

        private void Drain()
        {
            patienceLeft -= Time.deltaTime;
            customer.Request.SetPatience(patienceLeft / settings.LostPatienceSeconds);
            if (patienceLeft <= 0f) GiveUp();
        }

        private void GiveUp()
        {
            settlement.RecordIncident(IncidentType.LostCustomer, false, balance.LostCustomerGaveUpStars);
            var leaving = customer;
            Forget();
            leaving.StopFollow();
            leaving.CancelAwait();
            entryQueue.Dismiss(leaving);
            leaving.Say(settings.LostGiveUpLine, settings.LineSeconds);
            leaving.Farewell(false);
            leaving.ShowResult(false);
        }

        private void SendBack()
        {
            var returning = customer;
            Forget();
            entryQueue.Return(returning);
        }

        // 문을 열고 들어가 닫고, 잠시 뒤 다시 열고 나온다. 화장실 안은 보이지 않게 손님을 감춰 둔다.
        private IEnumerator VisitRestroom(Vector3 inside)
        {
            phase = Phase.InRestroom;
            var swing = new WaitForSeconds(restroomDoor.MoveSeconds);

            restroomDoor.SetOpen(true);
            yield return swing;
            yield return customer.StepThrough(inside);
            restroomDoor.SetOpen(false);
            yield return swing;
            customer.SetVisible(false);
            customer.Hush();

            yield return new WaitForSeconds(settings.RestroomSeconds);

            customer.SetVisible(true);
            restroomDoor.SetOpen(true);
            yield return swing;
            yield return customer.StepThrough(restroomFront);
            restroomDoor.SetOpen(false);
            customer.EndStepThrough(restroomFront);
            visit = null;
            SendBack();
        }

        // 화장실에 드나들던 중이면 그만두고 손님을 문 앞에 세운다.
        private void StopVisit()
        {
            if (visit == null) return;
            StopCoroutine(visit);
            visit = null;
            restroomDoor.SetOpen(false);
            if (customer != null) customer.EndStepThrough(restroomFront);
        }

        private void Forget()
        {
            phase = Phase.None;
            customer = null;
            session = null;
        }

        // 상영이 끝났다. 손님은 입장 줄이 내보낸다.
        private void HandleRecalled(Customer recalled)
        {
            if (recalled != customer) return;

            // 아직 오는 중이면 플레이어가 만난 적이 없고, 화장실에 간 손님은 이미 안내를 마쳤다.
            if (phase == Phase.Asking || phase == Phase.Following)
                settlement.RecordIncident(IncidentType.LostCustomer, false, balance.LostCustomerGaveUpStars);
            StopVisit();
            recalled.SetVisible(true);
            recalled.StopFollow();
            recalled.CancelAwait();
            recalled.Hush();
            Forget();
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            // 손님은 CustomerSpawner와 EntryQueue가 거둔다.
            planned.Clear();
            StopVisit();
            Forget();
        }
    }
}
