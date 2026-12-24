using System.Collections;
using System.Collections.Generic;
using System.Text;
using CinemaRush.Data;
using CinemaRush.Kitchen;
using CinemaRush.Orders;
using CinemaRush.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.UI
{
    /// <summary>
    /// 빌지 확대 화면. 영수증을 들고 [V]를 누르면 주문 내역을, 픽업존에 놓인 영수증을 누르면
    /// 그 주문의 트레이 전부와 견준 체크리스트를 보여 준다. 다시 누르거나 [Q]를 누르면 닫힌다. 멀리 가도 열려 있다.
    /// </summary>
    public class BillUI : MonoBehaviour
    {
        [SerializeField] private PlayerHands hands;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text numberText;
        [Tooltip("위에서부터 순서대로. 이 수보다 많은 줄은 보이지 않는다")]
        [SerializeField] private BillRow[] rows;
        [Tooltip("주문에 없는 물건")]
        [SerializeField] private TMP_Text extrasText;
        [Tooltip("빌지를 열면 닫는 키를 잠깐 알려 준다")]
        [SerializeField] private HintPopup closeHint;

        [Header("손님이 받아 갈 때")]
        [Tooltip("빌지가 아래로 내려가 사라지는 시간(초)")]
        [SerializeField, Min(0.05f)] private float slideSeconds = 0.45f;
        [Tooltip("내려가는 거리(캔버스 단위). 화면 밖까지 나갈 만큼")]
        [SerializeField, Min(0f)] private float slideDistance = 1200f;

        private readonly List<OrderChecklist.Row> checklist = new List<OrderChecklist.Row>();
        private readonly List<(ItemData item, int count)> extras = new List<(ItemData, int)>();
        private readonly List<bool> shownDone = new List<bool>();
        private InputAction cancelAction;
        private PickupZone zone;
        private Order shown;
        private Vector2 home;
        private Coroutine slide;

        /// <summary>픽업존의 체크리스트를 보고 있는지.</summary>
        public bool IsOpen => zone != null;

        private void Awake()
        {
            cancelAction = inputActions.FindAction("Player/Cancel", true);
            home = PanelRect.anchoredPosition;
        }

        private RectTransform PanelRect => (RectTransform)panel.transform;

        private void OnEnable()
        {
            hands.InspectChanged += HandleInspect;
            Close();
        }

        private void OnDisable()
        {
            hands.InspectChanged -= HandleInspect;
            Close();
        }

        private void Update()
        {
            if (!panel.activeSelf || SettingsMenuUI.IsOpen) return;
            if (!cancelAction.WasPressedThisFrame()) return;
            if (zone == null) hands.EndInspect();
            else Close();
        }

        /// <summary>픽업존의 빌지 체크리스트를 열고, 이미 열려 있으면 닫는다.</summary>
        public void Toggle(PickupZone target)
        {
            bool wasOpen = zone == target;
            Close();
            if (wasOpen || target.Order == null) return;

            zone = target;
            zone.Changed += Refresh;
            Show(zone.Order, zone.OrderContents(), false);
            if (closeHint != null) closeHint.Show("Q", "닫기");
        }

        /// <summary>보고 있던 빌지나 영수증을 연출 없이 바로 닫는다.</summary>
        public void ForceClose()
        {
            hands.EndInspect();
            Close();
        }

        private void Close()
        {
            if (zone != null) zone.Changed -= Refresh;
            zone = null;
            shown = null;
            if (slide != null) StopCoroutine(slide);
            slide = null;
            PanelRect.anchoredPosition = home;
            panel.SetActive(false);
            if (closeHint != null) closeHint.Hide();
        }

        // 호출한 주문의 빌지는 손님이 받아 갈 때만 없어진다. 바로 끄지 않고 아래로 내려보낸다.
        private void Dismiss()
        {
            if (zone != null) zone.Changed -= Refresh;
            zone = null;
            shown = null;
            if (closeHint != null) closeHint.Hide();
            if (slide == null && panel.activeSelf) slide = StartCoroutine(SlideOut());
        }

        private IEnumerator SlideOut()
        {
            for (float t = 0f; t < slideSeconds; t += Time.deltaTime)
            {
                float k = t / slideSeconds;
                PanelRect.anchoredPosition = home + Vector2.down * (slideDistance * k * k);
                yield return null;
            }
            slide = null;
            Close();
        }

        private bool HandedOver => shown != null && shown.State == OrderState.Called;

        private void Refresh()
        {
            if (zone.Order != shown)
            {
                if (HandedOver) Dismiss();
                else Close();
            }
            // 손님이 받아 가는 중에는 트레이 할당이 먼저 풀린다. 빈 내용으로 다시 그리지 않는다.
            else if (!HandedOver || zone.OrderContents().Count > 0) Show(shown, zone.OrderContents(), true);
        }

        private void HandleInspect(bool inspecting)
        {
            Receipt receipt = null;
            if (inspecting) hands.Inventory.MainSlot?.View.TryGetComponent(out receipt);

            if (receipt != null)
            {
                Close();
                Show(receipt.Order, null, false);
                if (closeHint != null) closeHint.Show("V", "닫기");
            }
            else if (zone == null && slide == null)
            {
                if (HandedOver) Dismiss();
                else Close();
            }
        }

        private void Show(Order order, IReadOnlyDictionary<ItemData, int> tray, bool animate)
        {
            shown = order;
            panel.SetActive(true);
            numberText.text = $"#{order.Number}";
            OrderChecklist.Build(order, tray, checklist, extras);

            for (int i = 0; i < rows.Length; i++)
            {
                if (i >= checklist.Count)
                {
                    rows[i].Hide();
                    continue;
                }
                var row = checklist[i];
                string label = row.Indented ? " ㄴ " + row.Name : row.Name;
                string count = tray == null || row.IsCombo ? row.Need.ToString() : $"{row.Have}/{row.Need}";
                bool newly = animate && row.Done && i < shownDone.Count && !shownDone[i];
                rows[i].Show(label, count, tray != null && row.Done, order.Number * 97 + i, newly);
            }

            shownDone.Clear();
            foreach (var row in checklist) shownDone.Add(row.Done);

            var text = new StringBuilder();
            foreach (var (item, count) in extras) text.Append("+ ").Append(item.DisplayName).Append(' ').Append(count).Append('\n');
            extrasText.text = text.ToString().TrimEnd();
        }
    }
}
