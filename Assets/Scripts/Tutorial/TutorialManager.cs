using System;
using System.Collections;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Intro;
using CinemaRush.Kitchen;
using CinemaRush.Orders;
using CinemaRush.Player;
using CinemaRush.Screening;
using CinemaRush.UI;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>
    /// 튜토리얼 단계를 순서대로 실행한다. 1일차는 게임 시작(또는 사무실 문을 처음 열 때), 2일차 어셔 교육은 그날 준비 단계에 시작한다.
    /// 튜토리얼 동안에는 영업 시계를 멈춰(자동 주문·인내심 정지) 신선도도 줄지 않는다.
    /// 첫 출근에 점장에게 해 봤다고 대답하면 도입부까지만 하고, 2·3일차 교육도 하지 않는다.
    /// 1일차 마지막의 근무 구간(<see cref="StepAction.StartShift"/>)부터는 시계와 신선도가 흐른다.
    /// </summary>
    [DefaultExecutionOrder(100)] // Start가 SaveSystem의 불러오기 뒤여야 일차를 안다.
    public class TutorialManager : MonoBehaviour
    {
        [SerializeField] private TutorialSequence sequence;
        [SerializeField] private TutorialSequence usherSequence;
        [SerializeField] private UsherTraining usher;
        [Tooltip("하루 전체를 처음 겪는 날(3일차)")]
        [SerializeField] private TutorialSequence fullDaySequence;
        [Tooltip("영업 준비 목록. 튜토리얼 중에는 단계가 요구할 때만 보인다")]
        [SerializeField] private PrepListUI prepList;
        [SerializeField] private InteractionSettings interaction;
        [Tooltip("playOnStart를 끄면 이 문을 처음 열 때 도입부를 건너뛴 단계부터 시작한다")]
        [SerializeField] private CabinetDoors startDoor;
        [Tooltip("게임을 시작하자마자 첫 출근 도입부부터 진행한다. 다른 기능을 시험할 때는 끈다")]
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private TutorialHUD hud;

        [Header("상태")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private PrepChecklist prepChecklist;
        [SerializeField] private OrderManager orders;
        [SerializeField] private FreshnessManager freshness;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private Popper popper;
        [SerializeField] private BillUI bill;
        [SerializeField] private ReceiptPrinter printer;

        [Header("근무 규칙")]
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private RudeCustomerManager rudeCustomers;
        [SerializeField] private LostCustomerManager lostCustomers;
        [SerializeField] private TicketCustomerManager ticketCustomers;
        [SerializeField] private PopcornComplaintManager popcornComplaints;
        [SerializeField] private DrinkComplaintManager drinkComplaints;

        [Header("도입부")]
        [SerializeField] private BossIntro boss;
        [SerializeField] private AttendanceMachine machine;
        [SerializeField] private AttendanceUI attendance;
        [SerializeField] private IntroSettings intro;

        [Tooltip("조건을 확인하는 간격(초)")]
        [SerializeField, Min(0.02f)] private float checkInterval = 0.2f;

        private readonly TutorialContext context = new TutorialContext();
        private readonly List<HighlightEffect> highlighted = new List<HighlightEffect>();
        private readonly List<GameObject> found = new List<GameObject>();
        private TutorialSequence active;
        private int index = -1;
        private float untilCheck;
        private bool staffTagDue;

        public bool IsRunning => index >= 0;
        /// <summary>튜토리얼을 마쳐 정식 명찰을 건네야 하는 상태. 세이브에 담는다.</summary>
        public bool StaffTagDue => staffTagDue;
        /// <summary>지금 노란색으로 강조한 대상. 화살표가 읽는다.</summary>
        public IReadOnlyList<HighlightEffect> Highlighted => highlighted;
        public TutorialStep Current => IsRunning ? active.Steps[index] : null;

        /// <summary>튜토리얼을 끝까지 마쳤거나 건너뛰었을 때.</summary>
        public event Action Finished;

        private void Awake()
        {
            context.Game = gameManager;
            context.Orders = orders;
            context.Hands = hands;
            context.Popper = popper;
            context.Bill = bill;
            context.Printer = printer;
            context.Boss = boss;
            context.Machine = machine;
            context.Attendance = attendance;
            context.NameTagItem = intro.NameTag;
            context.Usher = usher;
            context.Spawner = spawner;
        }

        private void OnEnable()
        {
            startDoor.FirstOpened += BeginFromDoor;
            gameManager.OnDayStarted += HandleDayStarted;
            gameManager.OnStateChanged += HandleState;
            popper.PopcornBurnt += HandleBurnt;
            spawner.ShiftProgressed += ShowInstruction;
        }

        private void OnDisable()
        {
            startDoor.FirstOpened -= BeginFromDoor;
            gameManager.OnDayStarted -= HandleDayStarted;
            gameManager.OnStateChanged -= HandleState;
            popper.PopcornBurnt -= HandleBurnt;
            spawner.ShiftProgressed -= ShowInstruction;
        }

        /// <summary>불러오기가 준비 단계를 알리기 전에 부른다.</summary>
        public void RestoreStaffTagDue(bool due) => staffTagDue = due;

        // 불러온 날이 2일차부터면 도입부를 하지 않는다. 그날의 교육은 준비 단계 알림이 시작한다.
        private void Start()
        {
            if (playOnStart && gameManager.CurrentDay == 1 && !boss.Experienced) Begin(sequence, 0);
        }

        // 게임 시작과 함께 시작하면 문은 상관없다. 건너뛴 뒤에 문을 열어도 다시 시작하지 않는다.
        private void BeginFromDoor()
        {
            if (playOnStart || gameManager.CurrentDay != 1 || boss.Experienced) return;
            int first = 0;
            while (first < sequence.Steps.Length && sequence.Steps[first].Condition is IntroCondition) first++;
            Begin(sequence, first);
        }

        // 이미 진행 중이거나 영업 준비 단계가 아니면 아무것도 하지 않는다.
        private void Begin(TutorialSequence target, int first)
        {
            if (IsRunning || gameManager.State != DayState.Prep || first >= target.Steps.Length) return;
            active = target;

            context.Order = null;
            context.PopcornBurnt = false;
            context.RememberHomes();
            prepChecklist.RequireAll = active != usherSequence;
            freshness.Frozen = !active.RunsClock;
            if (active.ConcessionOnly) SetConcessionOnly(true);
            if (active == usherSequence) usher.Prepare();
            // 점장 맞이는 첫 출근에만 한다. 다른 날의 출근 단계도 같은 조건을 쓴다.
            else if (active == sequence && active.Steps[first].Condition is IntroCondition) boss.Begin();
            Enter(first);
        }

        /// <summary>다음 단계로 넘어간다. 마지막 단계였으면 튜토리얼을 끝낸다.</summary>
        public void Advance()
        {
            if (!IsRunning) return;
            // 시간이 지나 넘어가는 단계는 안내일 뿐이라 완료 표시를 하지 않는다.
            if (index + 1 >= active.Steps.Length || LeavesIntroExperienced()) End();
            else Enter(index + 1, !(Current.Condition is WaitSecondsCondition));
        }

        // 해 봤다고 했으면 명찰을 다는 데까지인 도입부만 한다.
        private bool LeavesIntroExperienced() =>
            boss.Experienced && active == sequence && !(active.Steps[index + 1].Condition is IntroCondition);

        /// <summary>디버그용: 지금 단계에서 할 일을 대신 하고 다음 단계로 넘어간다.</summary>
        public void CompleteAndAdvance()
        {
            if (!IsRunning) return;

            var condition = Current.Condition;
            context.DropPoint = highlighted.Count > 0 ? highlighted[0].WorldBounds.center + Vector3.up * highlighted[0].WorldBounds.extents.y : (Vector3?)null;
            if (condition != null && !condition.IsMet(context)) condition.Complete(context);
            Advance();
        }

        /// <summary>남은 단계에서 할 일을 모두 대신 해서, 튜토리얼을 마친 상태로 일반 플레이에 돌아간다.</summary>
        public void Skip()
        {
            if (IsRunning) StartCoroutine(CompleteRemaining());
        }

        /// <summary>디버그: 진행 중인 튜토리얼을 접고 2일차 어셔 튜토리얼을 처음부터 시작한다.</summary>
        public void DebugBeginUsher()
        {
            if (IsRunning) End();
            boss.RestoreExperienced(false);
            gameManager.DebugJumpToDay(usher.Settings.Day);
        }

        /// <summary>디버그: 진행 중인 튜토리얼을 접고 3일차 튜토리얼을 처음부터 시작한다.</summary>
        public void DebugBeginFullDay()
        {
            if (IsRunning) End();
            boss.RestoreExperienced(false);
            gameManager.DebugJumpToDay(fullDaySequence.Day);
        }

        // 다른 것들이 새 날 준비를 마친 다음 프레임에 시작한다.
        private void HandleState(DayState next)
        {
            // 정산 화면은 시간을 멈추므로 퇴근하는 순간 튜토리얼을 끝낸다.
            if (next == DayState.Settlement && IsRunning) End();
            // 명찰을 안 받고 영업을 시작하면 점장은 자리로 돌아간다. 다음 준비 때 다시 건넨다.
            if (next == DayState.Open) boss.WithdrawStaffTag();
            if (next != DayState.Prep || boss.Experienced) return;

            int day = gameManager.CurrentDay;
            if (day == usher.Settings.Day) StartCoroutine(BeginNextFrame(usherSequence));
            else if (day == fullDaySequence.Day) StartCoroutine(BeginNextFrame(fullDaySequence));
            // 3일차 교육을 마친 다음 날부터, 점장이 "교육생"을 뗀 명찰을 건넨다. 안 받으면 다음 준비 때 다시 건넨다.
            else if (day > fullDaySequence.Day && staffTagDue && !boss.StaffTagReceived) StartCoroutine(OfferStaffTagNextFrame());
        }

        // 점장도 영업 준비가 되면 자리에 다시 앉으므로, 그 뒤에 건네야 말풍선과 받기가 남는다.
        private IEnumerator OfferStaffTagNextFrame()
        {
            yield return null;
            boss.OfferStaffTag();
        }

        private IEnumerator BeginNextFrame(TutorialSequence target)
        {
            yield return null;
            Begin(target, 0);
            if (target == fullDaySequence && active == target) staffTagDue = true;
        }

        // 없앤 물건이 실제로 사라진 뒤 다음 조건을 확인하도록 한 프레임에 한 단계씩 처리한다.
        private IEnumerator CompleteRemaining()
        {
            while (IsRunning)
            {
                CompleteAndAdvance();
                yield return null;
            }
        }

        private void Update()
        {
            if (!IsRunning) return;

            context.StepElapsed += Time.deltaTime;
            untilCheck -= Time.deltaTime;
            if (untilCheck > 0f) return;
            untilCheck = checkInterval;

            var condition = Current.Condition;
            if (condition == null || condition.IsMet(context)) Advance();
            // 치우거나 집어 들거나 기계를 켜면 가리킬 대상이 달라진다.
            else if (active == usherSequence || Current.SkipPoweredTargets) Refresh();
        }

        private void Refresh()
        {
            ClearHighlights();
            foreach (var id in Current.Highlights) Highlight(id);
        }

        private void Enter(int next, bool previousDone = false)
        {
            ClearHighlights();
            index = next;
            context.StepElapsed = 0f;
            untilCheck = checkInterval;

            var step = Current;
            // 디버그로 단계를 건너뛰어 영업 전이면, 주문을 받을 수 있게 영업부터 연다.
            if (step.CreateOrder && gameManager.State == DayState.Prep) OpenForDebug();
            if (step.CreateOrder && context.Order == null) context.Order = orders.CreateFixed(active.OrderCombo, 1);
            popper.SwitchLocked = step.LockPopperSwitch;
            if (step.Action == StepAction.StartShift) StartShift();
            else if (step.Action != StepAction.None) usher.Run(step.Action);
            foreach (var id in step.Highlights) Highlight(id);
            prepList.FollowTutorial(true, step.ShowPrepList);
            hud.Show(step.BuildInstruction(spawner.ShiftRemaining), active.StageNames, step.Stage, previousDone);
        }

        private void StartShift()
        {
            freshness.Frozen = false;
            spawner.BeginShift(active.ShiftCandidates, active.ShiftOrders, active.ShiftFirstDelaySeconds,
                active.ShiftIntervalSeconds);
            if (gameManager.State == DayState.Open) timeManager.Resume();
        }

        // 남은 손님 수가 문구에 들어가므로 줄 때마다 다시 띄운다.
        private void ShowInstruction()
        {
            if (!IsRunning || Current.Action != StepAction.StartShift) return;
            hud.Show(Current.BuildInstruction(spawner.ShiftRemaining), active.StageNames, Current.Stage);
        }

        private void SetConcessionOnly(bool on)
        {
            screening.ScheduleSuspended = on;
            rudeCustomers.RandomSuspended = on;
            lostCustomers.RandomSuspended = on;
            ticketCustomers.RandomSuspended = on;
            popcornComplaints.RandomSuspended = on;
            drinkComplaints.RandomSuspended = on;
        }

        private void OpenForDebug()
        {
            foreach (var machine in MachineReadyState.Instances) machine.PowerOn();
            gameManager.StartDay(skipPrepCheck: true);
        }

        private void End()
        {
            ClearHighlights();
            index = -1;
            if (active == usherSequence) usher.Release();
            if (active.ConcessionOnly) SetConcessionOnly(false);
            spawner.EndShift();
            boss.Finish();
            popper.SwitchLocked = false;
            prepChecklist.RequireAll = false;
            freshness.Frozen = false;
            prepList.FollowTutorial(false, false);
            hud.Show(string.Empty);
            // 어셔 교육을 중간에 건너뛰면 시계가 멈춘 채로 남지 않게 흘린다.
            if (gameManager.State == DayState.Open) timeManager.Resume();
            Finished?.Invoke();
        }

        /// <summary>id가 이것이면 튜토리얼 주문을 할당한 픽업존의 트레이를 강조한다.</summary>
        private const string OrderZoneId = "order_zone";
        /// <summary>실행 중에 생기는 대상. 좌석에 남은 것과 보관하지 않은 분실물.</summary>
        private const string LeftoversId = "leftovers";
        private const string LostItemId = "lost_item";
        /// <summary>지름길을 알려 주는 문. 한 번 열어 봤으면 더 가리키지 않는다.</summary>
        private const string StaffDoorId = "staff_door";

        private void Highlight(string id)
        {
            if (id == OrderZoneId)
            {
                var zone = context.Order != null ? orders.ZoneOf(context.Order) : null;
                if (zone != null) Highlight(zone.Tray.GetComponent<HighlightEffect>());
                return;
            }
            if (id == LeftoversId || id == LostItemId)
            {
                found.Clear();
                if (id == LeftoversId) usher.CollectLeftovers(found);
                else usher.CollectLostItems(found);
                foreach (var view in found) HighlightLoose(view.GetComponent<HighlightEffect>());
                return;
            }
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != id) continue;
                if (id == StaffDoorId && target.TryGetComponent(out CabinetDoors door) && door.OpenedOnce) continue;
                if (Current.SkipPoweredTargets && IsPowered(target)) continue;
                HighlightLoose(target.GetComponent<HighlightEffect>());
            }
        }

        // 튀김기처럼 예열을 거치는 기계는 누른 순간부터 켠 것으로 본다.
        private static bool IsPowered(TutorialTarget target)
        {
            var state = target.GetComponentInParent<MachineReadyState>();
            return state != null && (state.IsPoweredOn || state.IsWarmingUp);
        }

        // 이미 손에 든 것은 가리키지 않는다.
        private void HighlightLoose(HighlightEffect effect)
        {
            if (effect != null && effect.GetComponentInParent<PlayerHands>() == null) Highlight(effect);
        }

        private void Highlight(HighlightEffect effect)
        {
            if (effect == null) return;
            effect.Configure(interaction);
            effect.SetYellow();
            highlighted.Add(effect);
        }

        private void ClearHighlights()
        {
            foreach (var effect in highlighted)
                if (effect != null) effect.ClearTutorial();
            highlighted.Clear();
        }

        // StartDay가 시계를 흘린 직후에 온다.
        private void HandleDayStarted(int day)
        {
            if (IsRunning && !active.RunsClock) timeManager.Pause();
        }

        private void HandleBurnt()
        {
            if (IsRunning) context.PopcornBurnt = true;
        }
    }
}
