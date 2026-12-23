using CinemaRush.Interaction;
using CinemaRush.Orders;
using TMPro;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 출력된 영수증(빌지). 표면에 주문 내역을 적고, 손에 들면 읽을 수 있게 세운다.
    /// </summary>
    public class Receipt : MonoBehaviour, ICarryable, IClickable, IHandOffset
    {
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private TMP_Text linesText;
        [Header("손에 들었을 때의 자세(손 위치 기준)")]
        [SerializeField] private Vector3 heldPosition = new Vector3(-0.04f, 0.05f, -0.05f);
        [SerializeField] private Vector3 heldEuler = new Vector3(-72f, 0f, 0f);

        [Tooltip("손을 옮기는 값(손 위치 기준). 아래·뒤로 두면 영수증이 손가락보다 앞에 보인다")]
        [SerializeField] private Vector3 handOffset = new Vector3(0.025f, -0.04f, 0.14f);

        public Order Order { get; private set; }
        public Vector3 HandOffset => handOffset;
        /// <summary>픽업존의 빌지로 놓여 있는지.</summary>
        public bool IsAssigned => Zone() != null;

        public void Print(Order order)
        {
            Order = order;
            numberText.text = $"#{order.Number}";
            linesText.text = OrderText.Lines(order);
        }

        public void OnPicked()
        {
            transform.localPosition = heldPosition;
            transform.localRotation = Quaternion.Euler(heldEuler);
        }

        public void OnDropped() { }

        public string ClickDescription => Zone() != null ? "빌지 보기" : null;

        public void Click()
        {
            var zone = Zone();
            if (zone != null) zone.ToggleBill();
        }

        // 픽업존에 할당된 영수증일 때만 그 픽업존을 돌려준다.
        private PickupZone Zone()
        {
            var zone = GetComponentInParent<PickupZone>();
            return zone != null && zone.Bill == this ? zone : null;
        }
    }
}
