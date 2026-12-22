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
    /// 트레이와 견준 체크리스트를 보여 준다. 다시 누르거나 [Q]를 누르거나 멀어지면 닫힌다.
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
        [Tooltip("체크리스트를 연 채로 이보다 멀어지면 닫는다(m)")]
        [SerializeField, Min(0.5f)] private float closeDistance = 3f;

        [Tooltip("빌지를 열면 닫는 키를 잠깐 알려 준다")]
        [SerializeField] private HintPopup closeHint;

        private readonly List<OrderChecklist.Row> checklist = new List<OrderChecklist.Row>();
        private readonly List<(ItemData item, int count)> extras = new List<(ItemData, int)>();
        private readonly List<bool> shownDone = new List<bool>();
        private InputAction cancelAction;
        private PickupZone zone;
        private Order shown;

        private void Awake() => cancelAction = inputActions.FindAction("Player/Cancel", true);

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
            if (!panel.activeSelf) return;
            bool cancel = cancelAction.WasPressedThisFrame();
            if (zone == null)
            {
                if (cancel) hands.EndInspect();
            }
            else if (cancel || (zone.transform.position - hands.transform.position).sqrMagnitude > closeDistance * closeDistance)
                Close();
        }

        /// <summary>픽업존의 빌지 체크리스트를 열고, 이미 열려 있으면 닫는다.</summary>
        public void Toggle(PickupZone target)
        {
            bool wasOpen = zone == target;
            Close();
            if (wasOpen || target.Order == null) return;

            zone = target;
            zone.Changed += Refresh;
            Show(zone.Order, zone.Tray.Contents, false);
            if (closeHint != null) closeHint.Show("Q", "닫기");
        }

        private void Close()
        {
            if (zone != null) zone.Changed -= Refresh;
            zone = null;
            shown = null;
            panel.SetActive(false);
            if (closeHint != null) closeHint.Hide();
        }

        private void Refresh()
        {
            if (zone.Order != shown) Close();
            else Show(shown, zone.Tray.Contents, true);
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
            else if (zone == null) Close();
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
