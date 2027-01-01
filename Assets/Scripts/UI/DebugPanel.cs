using CinemaRush.Intro;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Kitchen;
using CinemaRush.Orders;
using CinemaRush.Player;
using CinemaRush.Screening;
using CinemaRush.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 개발용 디버그 패널(이슈 #2). 백틱(`) 키로 열고 닫으며 개발 빌드·에디터에서만 동작한다.
    /// 오브젝트·레이아웃은 씬에 두고 이 스크립트는 버튼 연결과 상태 문구만 갱신한다.
    /// 항목마다 머리글 아래에 버튼 한 줄을 둔다. 상영관 항목은 관마다 하나씩이다.
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
        [System.Serializable]
        private struct RoomButtons
        {
            public Button entry;
            [Tooltip("누를 때마다 회차가 입장 → 상영 → 퇴장으로 넘어간다")]
            public Button skip;
            [Tooltip("상영 중으로 맞추고 점검을 새로 요청한다")]
            public Button requestCheck;
            [Tooltip("점검 마감 시각으로 넘겨 놓친 것으로 만든다")]
            public Button missCheck;
            [Tooltip("누를 때마다 온도 → 화면 → 소리 → 모두 순서로 이상을 넣고 점검을 요청한다")]
            public Button anomaly;
            [Tooltip("온도 이상을 넣고 맞게 보고한 것으로 해 온도조절기를 바로 푼다")]
            public Button temperature;
            [Tooltip("상영 중으로 맞추고 영사기를 고장 낸다")]
            public Button fault;
            [Tooltip("영사 고장을 제한 시각으로 넘겨 방치한 것으로 만든다")]
            public Button missFault;
            [Tooltip("좌석에 치울 것을 종류별로 하나씩 남긴다")]
            public Button mess;
            [Tooltip("진행 중인 청소를 마감이 지난 것으로 만든다")]
            public Button missClean;
        }

        [Tooltip("열고 닫을 패널 루트. 이 컴포넌트가 붙은 오브젝트 자식이어야 닫혀도 단축키가 동작한다")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text statusLabel;

        [Header("팝퍼기")]
        [SerializeField] private Popper popper;
        [SerializeField] private Button startCookingButton;
        [SerializeField] private Button spawnPopcornButton;
        [SerializeField] private Button spawnBurntButton;
        [SerializeField] private Button cleanButton;

        [Header("튀김기 (버튼은 모든 바구니에 적용)")]
        [SerializeField] private FryerBasket[] fryerBaskets;
        [Tooltip("튀김 테스트에 넣을 재료")]
        [SerializeField] private ItemData fryIngredient;
        [SerializeField] private Button fryStartButton;
        [SerializeField] private Button fryFinishButton;
        [SerializeField] private Button fryBurnButton;
        [SerializeField] private Button fryLiftButton;
        [SerializeField] private Button fryClearButton;

        [Header("전자레인지")]
        [SerializeField] private Microwave microwave;
        [Tooltip("전자레인지 테스트에 넣을 재료")]
        [SerializeField] private ItemData microwaveIngredient;
        [SerializeField] private Button microwaveStartButton;
        [SerializeField] private Button microwaveFinishButton;
        [SerializeField] private Button microwaveClearButton;

        [Header("음료 디스펜서 (+1은 탄산 주문도 만든다. 느낌표는 디스펜서가 모두 꺼졌을 때)")]
        [SerializeField] private Button sodaOrderButton;
        [SerializeField] private Button sodaClearButton;

        [Header("주문")]
        [SerializeField] private OrderManager orderManager;
        [SerializeField] private Button addOrderButton;

        [Header("튜토리얼")]
        [SerializeField] private TutorialManager tutorial;
        [SerializeField] private Button tutorialNextButton;
        [SerializeField] private Button tutorialSkipButton;
        [SerializeField] private Button usherTutorialButton;
        [SerializeField] private Button fullDayTutorialButton;

        [Header("상영관")]
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private IncidentManager incidents;
        [SerializeField] private CleaningManager cleaning;
        [Tooltip("관 번호 순서")]
        [SerializeField] private RoomButtons[] roomButtons;

        [Header("청불 검표 (1관)")]
        [SerializeField] private EntryQueue entryQueue;
        [SerializeField] private Button adultEntryButton;
        [Tooltip("누를 때마다 다음에 볼 손님 유형이 무작위 → 정상 → 미성년 → 도용 → 위조로 바뀐다")]
        [SerializeField] private Button visitorKindButton;
        [SerializeField] private TMP_Text visitorKindText;

        [Header("분실물")]
        [SerializeField] private LostItemManager lostItems;
        [Tooltip("주인을 바로 부른다. 보관한 물건이 없으면 보관함에 하나 넣는다")]
        [SerializeField] private Button callOwnerButton;

        [Header("하위 패널 (같은 자리에 열리므로 한 번에 하나만 켠다)")]
        [Tooltip("관 번호 순서")]
        [SerializeField] private Button[] roomPanelButtons;
        [SerializeField] private GameObject[] roomPanels;

        [Header("손님 이벤트 (하위 패널)")]
        [SerializeField] private Button eventPanelButton;
        [SerializeField] private GameObject eventPanel;
        [Tooltip("이 버튼 자체가 아이템 패널을 여닫는다(DebugItemSpawner)")]
        [SerializeField] private Button itemPanelButton;
        [SerializeField] private GameObject itemPanel;
        [Tooltip("품목 버튼과 팝업은 DebugStockAdjuster가 맡는다")]
        [SerializeField] private Button stockPanelButton;
        [SerializeField] private GameObject stockPanel;
        [SerializeField] private LostCustomerManager lostCustomers;
        [Tooltip("상영 중인 관의 손님 한 명을 바로 길 잃게 한다")]
        [SerializeField] private Button callLostButton;
        [SerializeField] private TicketCustomerManager ticketCustomers;
        [SerializeField] private Button callTicketButton;
        [Header("바로 영업")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private AttendanceMachine attendance;
        [SerializeField] private Button openNowButton;
        [Tooltip("남은 영업을 건너뛰고 바로 정산한다. 영업 전이면 열었다가 마감한다")]
        [SerializeField] private Button closeNowButton;
        [SerializeField] private PopcornComplaintManager popcornComplaints;
        [SerializeField] private DrinkComplaintManager drinkComplaints;
        [SerializeField] private Button callDrinkButton;
        [SerializeField] private Button callPopcornButton;

        [Header("진상 손님")]
        [SerializeField] private RudeCustomerManager rudeCustomers;
        [Tooltip("그 종류를 바로 부른다. RudeCustomerManager의 종류 순서")]
        [SerializeField] private Button[] callRudeButtons;
        [Tooltip("난동 시간을 바로 끝내 방치한 것으로 만든다")]
        [SerializeField] private Button rudeGiveUpButton;

        [Header("평판 (누르면 별 연출이 보이게 패널을 닫는다)")]
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private Button[] starButtons;
        [Tooltip("버튼마다 올리거나 내릴 별. starButtons와 같은 순서")]
        [SerializeField] private float[] starSteps = { -0.5f, -0.1f, 0.1f, 0.5f };

        [Header("패널이 열린 동안 멈출 플레이어 조작")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;

        // VisitorKind 순서.
        private static readonly string[] VisitorKindNames = { "정상", "미성년", "도용", "위조" };

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
                return;
            }

            Bind(startCookingButton, () => popper.DebugStartCooking());
            Bind(spawnPopcornButton, () => popper.DebugSpawnPopcorn());
            Bind(spawnBurntButton, () => popper.DebugSpawnBurnt());
            Bind(cleanButton, () => popper.DebugClean());
            Bind(fryStartButton, () => ForEachBasket(b => b.DebugStartCooking(fryIngredient)));
            Bind(fryFinishButton, () => ForEachBasket(b => b.DebugFinish(fryIngredient)));
            Bind(fryBurnButton, () => ForEachBasket(b => b.DebugBurn(fryIngredient)));
            Bind(fryLiftButton, () => ForEachBasket(b => b.DebugLift()));
            Bind(fryClearButton, () => ForEachBasket(b => b.DebugClear()));
            Bind(microwaveStartButton, () => microwave.DebugStartCooking(microwaveIngredient));
            Bind(microwaveFinishButton, () => microwave.DebugFinish(microwaveIngredient));
            Bind(microwaveClearButton, () => microwave.DebugClear());
            Bind(sodaOrderButton, () => orderManager.CreateDrink());
            Bind(sodaClearButton, () => SodaTower.SetPendingSodaOrders(0));
            Bind(addOrderButton, () => orderManager.Create());
            Bind(tutorialNextButton, () => tutorial.CompleteAndAdvance());
            Bind(tutorialSkipButton, () => tutorial.Skip());
            Bind(usherTutorialButton, () => tutorial.DebugBeginUsher());
            Bind(fullDayTutorialButton, () => tutorial.DebugBeginFullDay());
            Bind(callOwnerButton, CallOwner);
            Bind(openNowButton, () => ShowRude(OpenNow(), "영업 시작", "영업 준비 중이 아니거나 튜토리얼 중"));
            Bind(closeNowButton, () => ShowRude(CloseNow(), "영업 종료", "튜토리얼 중"));
            Bind(eventPanelButton, () => ToggleSubPanel(eventPanel));
            // 아이템 패널은 DebugItemSpawner가 여닫으므로 나머지만 닫는다.
            Bind(itemPanelButton, () => CloseSubPanels(itemPanel));
            Bind(stockPanelButton, () => ToggleSubPanel(stockPanel));
            for (int i = 0; i < roomPanelButtons.Length; i++)
            {
                var roomPanel = roomPanels[i];
                Bind(roomPanelButtons[i], () => ToggleSubPanel(roomPanel));
            }
            CloseSubPanels(null);
            Bind(callLostButton, () => ShowRude(lostCustomers.DebugCall(), "길 잃은 손님이 오는 중", "앉은 손님이 있는 상영이 없음"));
            Bind(callTicketButton, () => ShowRude(ticketCustomers.DebugCall(), "표 손님이 오는 중", "영업 중이 아니거나 살 수 있는 표가 없음"));
            Bind(callPopcornButton, () => ShowRude(popcornComplaints.DebugCall(), "팝콘 손님이 오는 중", "영업 중이 아니거나 이미 와 있거나 재고 없음"));
            Bind(callDrinkButton, () => ShowRude(drinkComplaints.DebugCall(), "음료 손님이 오는 중", "영업 중이 아니거나 이미 와 있거나 재고 없음"));
            Bind(adultEntryButton, StartAdult);
            Bind(visitorKindButton, NextVisitorKind);
            for (int i = 0; i < callRudeButtons.Length; i++)
            {
                int kind = i;
                Bind(callRudeButtons[i], () => ShowRude(rudeCustomers.DebugCall(kind), "진상 손님이 오는 중", "영업 중이 아니거나 이미 와 있음"));
            }
            for (int i = 0; i < starButtons.Length; i++)
            {
                float step = starSteps[i];
                Bind(starButtons[i], () => ChangeStars(step));
            }
            Bind(rudeGiveUpButton, () => ShowRude(rudeCustomers.DebugGiveUp(), "진상 손님 방치", "난동 중인 손님이 없음"));
            for (int i = 0; i < roomButtons.Length; i++)
            {
                int room = i;
                Bind(roomButtons[i].entry, () => screening.StartNow(room));
                Bind(roomButtons[i].skip, () => SkipSession(room));
                Bind(roomButtons[i].requestCheck, () => ShowCheck(room, checks.DebugRequest(room), "점검 요청"));
                Bind(roomButtons[i].missCheck, () => ShowCheck(room, checks.DebugMiss(room), "점검 놓침"));
                Bind(roomButtons[i].anomaly, () => NextAnomaly(room));
                Bind(roomButtons[i].temperature, () => TemperatureAnomaly(room));
                Bind(roomButtons[i].fault, () => ShowFault(room, incidents.DebugFault(room), "영사 고장"));
                Bind(roomButtons[i].mess, () =>
                {
                    cleaning.DebugMess(room);
                    ShowClean(room, true, "어지르기");
                });
                Bind(roomButtons[i].missClean, () => ShowClean(room, cleaning.DebugMiss(room), "청소 놓침"));
                Bind(roomButtons[i].missFault, () => ShowFault(room, incidents.DebugMiss(room), "고장 방치"));
            }
            if (panel != null) panel.SetActive(false);
        }

        // 출근을 찍고 머신을 모두 켠 뒤 영업을 연다. 튜토리얼 중에는 단계가 어긋나므로 열지 않는다.
        private bool OpenNow()
        {
            if (gameManager.State != DayState.Prep || tutorial.IsRunning) return false;
            attendance.ClockIn();
            foreach (var machine in MachineReadyState.Instances) machine.PowerOn();
            gameManager.StartDay(skipPrepCheck: true);
            return true;
        }

        private bool CloseNow()
        {
            if (tutorial.IsRunning || (gameManager.State == DayState.Prep && !OpenNow())) return false;
            // 정산 화면이 조작을 끄기 전에 패널을 닫아야 조작이 다시 켜지지 않는다.
            SetOpen(false);
            if (gameManager.State == DayState.Open) gameManager.EndDay();
            else gameManager.ClockOut();
            return true;
        }

        private void OnEnable()
        {
            if (popper != null) popper.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            if (popper != null) popper.PhaseChanged -= OnPhaseChanged;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            // 모니터 확대나 정산 중에 열고 닫으면 플레이어 조작이 먼저 켜지므로 막는다.
            if (keyboard != null && keyboard.backquoteKey.wasPressedThisFrame && !MonitorZoomView.IsOpen && !SettingsMenuUI.IsOpen && !SettlementUI.IsOpen) SetOpen(!IsOpen);
        }

        /// <summary>열려 있으면 닫는다.</summary>
        public void Close()
        {
            if (IsOpen) SetOpen(false);
        }

        private void ToggleSubPanel(GameObject sub)
        {
            bool open = !sub.activeSelf;
            CloseSubPanels(null);
            sub.SetActive(open);
        }

        private void CloseSubPanels(GameObject except)
        {
            foreach (var sub in roomPanels)
                if (sub != null && sub != except) sub.SetActive(false);
            if (eventPanel != null && eventPanel != except) eventPanel.SetActive(false);
            if (itemPanel != null && itemPanel != except) itemPanel.SetActive(false);
            if (stockPanel != null && stockPanel != except) stockPanel.SetActive(false);
            // 다시 열 때 이전 품목의 팝업이 남아 있지 않게 한다.
            if (TryGetComponent(out DebugStockAdjuster adjuster)) adjuster.ClosePopup();
        }

        private void SetOpen(bool open)
        {
            if (panel == null) return;
            panel.SetActive(open);

            // 플레이어 스크립트를 끄면 시점 회전이 멈추고 커서가 풀린다(켜면 다시 잠긴다).
            if (playerController != null) playerController.enabled = !open;
            if (playerInteractor != null) playerInteractor.enabled = !open;
            if (open && popper != null) OnPhaseChanged(popper.Phase);
        }

        private void OnPhaseChanged(PopperPhase phase)
        {
            if (statusLabel != null && IsOpen) statusLabel.text = $"팝퍼기: {phase}";
        }

        private void SkipSession(int room)
        {
            var session = screening.Skip(room);
            if (statusLabel != null && session != null) statusLabel.text = $"{room + 1}관: {session.Phase}";
        }

        private void ShowCheck(int room, bool done, string result)
        {
            if (statusLabel != null) statusLabel.text = $"{room + 1}관: {(done ? result : "퇴장 중에는 점검할 수 없음")}";
        }

        private int anomalyStep;

        private void NextAnomaly(int room)
        {
            var kinds = new[]
            {
                (CheckKind.Temperature, "온도 이상"), (CheckKind.Screen, "화면 이상"), (CheckKind.Sound, "소리 이상"),
                (CheckKind.Temperature | CheckKind.Screen | CheckKind.Sound, "모두 이상"),
            };
            var (kind, name) = kinds[anomalyStep++ % kinds.Length];
            ShowCheck(room, checks.DebugAnomaly(room, kind), name);
        }

        private void TemperatureAnomaly(int room)
        {
            var target = screening.Rooms[room];
            if (checks.NeedsFix(target, CheckKind.Temperature))
            {
                ShowCheck(room, true, "이미 온도 조절 중");
                return;
            }
            bool done = checks.DebugAnomaly(room, CheckKind.Temperature);
            if (done) checks.DebugReport(screening.Current(room));
            // 가 보고 아직 보고하지 않은 다른 점검이 있으면 보고를 대신하지 않는다.
            ShowCheck(room, done, checks.NeedsFix(target, CheckKind.Temperature) ? "온도 이상 (보고 완료)" : "다른 관을 먼저 보고해야 함");
        }

        private void ShowFault(int room, bool done, string result)
        {
            if (statusLabel != null) statusLabel.text = $"{room + 1}관: {(done ? result : "퇴장 중이거나 이미 고장 남")}";
        }

        private void ShowClean(int room, bool done, string result)
        {
            if (statusLabel != null) statusLabel.text = $"{room + 1}관: {(done ? result : "치울 것이 없음")}";
        }

        private void StartAdult()
        {
            bool done = screening.StartAdultNow(0);
            if (statusLabel != null) statusLabel.text = done ? "1관: 청불 입장 시작" : "1관: 진행 중인 회차가 있거나 청불 편성이 없음";
        }

        private void NextVisitorKind()
        {
            int next = entryQueue.DebugKind.HasValue ? (int)entryQueue.DebugKind.Value + 1 : 0;
            entryQueue.DebugKind = next < VisitorKindNames.Length ? (VisitorKind?)next : null;
            visitorKindText.text = "손님: " + (entryQueue.DebugKind.HasValue ? VisitorKindNames[next] : "무작위");
        }

        private void CallOwner()
        {
            bool done = lostItems.DebugCallOwner();
            if (statusLabel != null) statusLabel.text = done ? "분실물 주인이 오는 중" : "영업 중이 아니거나 이미 와 있음";
        }

        private void ShowRude(bool done, string result, string failed)
        {
            if (statusLabel != null) statusLabel.text = done ? result : failed;
        }

        private void ChangeStars(float step)
        {
            // 패널이 오른쪽 위의 별을 가린다.
            SetOpen(false);
            reputation.Apply(step);
        }

        private void ForEachBasket(System.Action<FryerBasket> action)
        {
            foreach (var basket in fryerBaskets)
                if (basket != null) action(basket);
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }
    }
}
