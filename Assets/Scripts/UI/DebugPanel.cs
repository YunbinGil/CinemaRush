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
    /// 지금은 설비 항목(팝퍼기, 튀김기, 전자레인지)만 있고,
    /// 튜토리얼·시간 건너뛰기, 돈·아이템 지급은 #2에서 이어서 붙인다.
    /// </summary>
    public class DebugPanel : MonoBehaviour
    {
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

        [Header("상영관 (시간표가 생기기 전까지 손으로 켜고 끈다)")]
        [Tooltip("관 번호 순서. 같은 자리의 버튼이 그 관을 켜고 끈다")]
        [SerializeField] private ScreenRoom[] screenRooms;
        [SerializeField] private Button[] screeningButtons;
        [SerializeField] private EntryQueue entryQueue;
        [SerializeField] private Button entryButton;

        [Header("패널이 열린 동안 멈출 플레이어 조작")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;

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
            for (int i = 0; i < screeningButtons.Length; i++)
            {
                int room = i;
                Bind(screeningButtons[i], () => ToggleScreening(room));
            }
            Bind(entryButton, () => entryQueue.StartNow());
            if (panel != null) panel.SetActive(false);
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

        private void ToggleScreening(int index)
        {
            var room = screenRooms[index];
            room.SetScreening(!room.IsScreening);
            if (statusLabel != null) statusLabel.text = $"{index + 1}관: 상영 {(room.IsScreening ? "시작" : "끝")}";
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
