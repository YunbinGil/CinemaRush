using CinemaRush.Kitchen;
using CinemaRush.Orders;
using CinemaRush.Player;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>영수증을 들고 [V]를 누르면 주문 내역을 크게 보여 준다. 체크리스트는 픽업존(#13)에서 더한다.</summary>
    public class BillUI : MonoBehaviour
    {
        [SerializeField] private PlayerHands hands;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private TMP_Text linesText;

        private void OnEnable()
        {
            hands.InspectChanged += HandleInspect;
            panel.SetActive(false);
        }

        private void OnDisable() => hands.InspectChanged -= HandleInspect;

        private void HandleInspect(bool inspecting)
        {
            Receipt receipt = null;
            if (inspecting) hands.Inventory.MainSlot?.View.TryGetComponent(out receipt);

            panel.SetActive(receipt != null);
            if (receipt == null) return;
            numberText.text = $"#{receipt.Order.Number}";
            linesText.text = OrderText.Lines(receipt.Order);
        }
    }
}
