using CinemaRush.Kitchen;
using CinemaRush.Orders;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 모니터 화면(월드 캔버스)의 주문 목록. 카드와 버튼은 씬에 두고 내용만 갱신한다.
    /// 모니터가 꺼져 있으면 화면을 숨긴다.
    /// </summary>
    public class OrderMonitorUI : MonoBehaviour
    {
        [SerializeField] private OrderManager orders;
        [SerializeField] private MachineReadyState power;
        [SerializeField] private GameObject screen;
        [Tooltip("격자 순서대로. 이 수보다 많은 주문은 보이지 않는다")]
        [SerializeField] private OrderCard[] cards;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private GameObject emptyLabel;
        [SerializeField] private Button acceptButton;
        [SerializeField] private Button callButton;

        private Order selected;

        private void Awake()
        {
            foreach (var card in cards) card.Clicked += Select;
            acceptButton.onClick.AddListener(() => orders.Accept(selected));
            callButton.onClick.AddListener(() => orders.Call(selected));
        }

        private void OnEnable()
        {
            orders.Changed += Refresh;
            power.Changed += RefreshPower;
            RefreshPower();
            Refresh();
        }

        private void OnDisable()
        {
            orders.Changed -= Refresh;
            power.Changed -= RefreshPower;
        }

        private void Select(OrderCard card)
        {
            selected = card.Order;
            Refresh();
        }

        private void RefreshPower()
        {
            screen.SetActive(power.IsPoweredOn);
            if (power.IsPoweredOn) scroll.verticalNormalizedPosition = 1f;
        }

        private void Refresh()
        {
            var list = orders.Orders;
            bool stillListed = false;
            for (int i = 0; i < cards.Length; i++)
            {
                if (i >= list.Count)
                {
                    cards[i].Hide();
                    continue;
                }
                stillListed |= list[i] == selected;
                cards[i].Show(list[i], list[i] == selected);
            }
            if (!stillListed) selected = null;

            emptyLabel.SetActive(list.Count == 0);
            acceptButton.interactable = selected != null && selected.State == OrderState.Waiting;
            callButton.interactable = selected != null && selected.State == OrderState.Accepted;
        }
    }
}
