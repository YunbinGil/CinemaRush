using System;
using System.Collections;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Intro;
using CinemaRush.Kitchen;
using CinemaRush.Orders;
using CinemaRush.Player;
using CinemaRush.UI;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>
    /// 튜토리얼 단계를 순서대로 실행한다. 사무실 문을 처음 열면 시작한다.
    /// 튜토리얼 동안에는 영업 시계를 멈춰(자동 주문·인내심 정지) 신선도도 줄지 않는다.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        [SerializeField] private TutorialSequence sequence;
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

        [Header("도입부")]
        [SerializeField] private BossIntro boss;
        [SerializeField] private AttendanceMachine machine;
        [SerializeField] private AttendanceUI attendance;
        [SerializeField] private IntroSettings intro;

        [Tooltip("조건을 확인하는 간격(초)")]
        [SerializeField, Min(0.02f)] private float checkInterval = 0.2f;

        private readonly TutorialContext context = new TutorialContext();
        private readonly List<HighlightEffect> highlighted = new List<HighlightEffect>();
        private int index = -1;
        private float untilCheck;

        public bool IsRunning => index >= 0;
        /// <summary>지금 노란색으로 강조한 대상. 화살표가 읽는다.</summary>
        public IReadOnlyList<HighlightEffect> Highlighted => highlighted;
        public TutorialStep Current => IsRunning ? sequence.Steps[index] : null;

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
        }

        private void OnEnable()
        {
            startDoor.FirstOpened += BeginFromDoor;
            gameManager.OnDayStarted += HandleDayStarted;
            popper.PopcornBurnt += HandleBurnt;
        }

        private void OnDisable()
        {
            startDoor.FirstOpened -= BeginFromDoor;
            gameManager.OnDayStarted -= HandleDayStarted;
            popper.PopcornBurnt -= HandleBurnt;
        }

        private void Start()
        {
            if (playOnStart) Begin(0);
        }

        // 게임 시작과 함께 시작하면 문은 상관없다. 건너뛴 뒤에 문을 열어도 다시 시작하지 않는다.
        private void BeginFromDoor()
        {
            if (playOnStart) return;
            int first = 0;
            while (first < sequence.Steps.Length && sequence.Steps[first].Condition is IntroCondition) first++;
            Begin(first);
        }

        // 이미 진행 중이거나 영업 준비 단계가 아니면 아무것도 하지 않는다.
        private void Begin(int first)
        {
            if (IsRunning || gameManager.State != DayState.Prep || first >= sequence.Steps.Length) return;

            context.Order = null;
            context.PopcornBurnt = false;
            context.RememberHomes();
            prepChecklist.RequireAll = true;
            freshness.Frozen = true;
            if (sequence.Steps[first].Condition is IntroCondition) boss.Begin();
            Enter(first);
        }

        /// <summary>다음 단계로 넘어간다. 마지막 단계였으면 튜토리얼을 끝낸다.</summary>
        public void Advance()
        {
            if (!IsRunning) return;
            if (index + 1 < sequence.Steps.Length) Enter(index + 1);
            else End();
        }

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
        }

        private void Enter(int next)
        {
            ClearHighlights();
            index = next;
            context.StepElapsed = 0f;
            untilCheck = checkInterval;

            var step = Current;
            // 디버그로 단계를 건너뛰어 영업 전이면, 주문을 받을 수 있게 영업부터 연다.
            if (step.CreateOrder && gameManager.State == DayState.Prep) OpenForDebug();
            if (step.CreateOrder && context.Order == null) context.Order = orders.CreateFixed(sequence.OrderCombo, 1);
            popper.SwitchLocked = step.LockPopperSwitch;
            foreach (var id in step.Highlights) Highlight(id);
            hud.Show(step.BuildInstruction());
        }

        private void OpenForDebug()
        {
            foreach (var machine in MachineReadyState.Instances) machine.PowerOn();
            gameManager.StartDay();
        }

        private void End()
        {
            ClearHighlights();
            index = -1;
            boss.Finish();
            popper.SwitchLocked = false;
            prepChecklist.RequireAll = false;
            freshness.Frozen = false;
            hud.Show(string.Empty);
            if (gameManager.State == DayState.Open) timeManager.Resume();
            Finished?.Invoke();
        }

        /// <summary>id가 이것이면 튜토리얼 주문을 할당한 픽업존의 트레이를 강조한다.</summary>
        private const string OrderZoneId = "order_zone";

        private void Highlight(string id)
        {
            if (id == OrderZoneId)
            {
                var zone = context.Order != null ? orders.ZoneOf(context.Order) : null;
                if (zone != null) Highlight(zone.Tray.GetComponent<HighlightEffect>());
                return;
            }
            foreach (var target in TutorialTarget.Instances)
                if (target.Id == id) Highlight(target.GetComponent<HighlightEffect>());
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
            if (IsRunning) timeManager.Pause();
        }

        private void HandleBurnt()
        {
            if (IsRunning) context.PopcornBurnt = true;
        }
    }
}
