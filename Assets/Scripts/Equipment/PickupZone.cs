using System;
using System.Collections.Generic;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Orders;
using CinemaRush.Player;
using CinemaRush.UI;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 픽업존 한 곳. 영수증(빌지)을 [C]로 트레이에 내려놓으면 그 주문이 할당되고, 영수증을 다시 주우면 풀린다.
    /// 음식은 [C]로 트레이에 올린다. 손님을 호출한 뒤에는 트레이에 있는 것을 움직일 수 없다.
    /// 같은 주문의 영수증을 여러 곳에 놓으면 그 트레이들을 합쳐 한 주문으로 본다.
    /// </summary>
    public class PickupZone : MonoBehaviour, IPlacementSurface
    {
        [SerializeField] private OrderManager orders;
        [SerializeField] private Tray tray;
        [Tooltip("할당한 영수증이 놓일 자리와 방향")]
        [SerializeField] private Transform billPoint;
        [SerializeField] private BillUI billUI;
        [Tooltip("호출된 손님이 와서 서는 자리와 바라보는 방향")]
        [SerializeField] private Transform customerPoint;

        private Receipt bill;

        public Tray Tray => tray;
        public Receipt Bill => bill;
        public Transform CustomerPoint => customerPoint;
        public Order Order => bill != null ? bill.Order : null;

        /// <summary>이 주문의 트레이들 중 어느 것이든 할당이나 내용이 바뀌었을 때.</summary>
        public event Action Changed;

        // 프리팹은 씬 오브젝트를 담지 못하므로, 비어 있으면 씬에서 찾는다. 새 픽업존은 끌어다 놓기만 하면 된다.
        private void Awake()
        {
            if (orders == null) orders = FindAnyObjectByType<OrderManager>();
            if (billUI == null) billUI = FindAnyObjectByType<BillUI>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            tray.Changed += HandleTray;
            orders.Changed += Sync;
            orders.TraysChanged += NotifyChanged;
        }

        private void OnDisable()
        {
            tray.Changed -= HandleTray;
            orders.Changed -= Sync;
            orders.TraysChanged -= NotifyChanged;
        }

        public void Receive(ItemInstance item)
        {
            if (item.View.TryGetComponent(out Receipt receipt) && bill == null && orders.Assign(receipt.Order, this))
            {
                Attach(receipt);
                return;
            }
            // 도구나 시트, 분실물을 트레이에 담으면 손님에게 건넬 때 함께 사라지므로 위에 놓이기만 한다.
            if (item.Data.Kind is ItemKind.Tool or ItemKind.Sheet or ItemKind.LostItem or ItemKind.Refill) return;
            item.View.transform.SetParent(tray.transform, true);
        }

        /// <summary>놓여 있는 빌지를 눌렀을 때 체크리스트를 열고 닫는다.</summary>
        public void ToggleBill() => billUI.Toggle(this);

        /// <summary>이 주문에 할당한 모든 트레이의 품목별 수량 합.</summary>
        public IReadOnlyDictionary<ItemData, int> OrderContents() => orders.ContentsOf(Order);

        /// <summary>손님이 트레이를 받아 간다. 빌지는 주문이 빠질 때 프린터가 먼저 치운다.</summary>
        public void HandOver() => tray.Clear();

        private void Attach(Receipt receipt)
        {
            bill = receipt;
            // 자식이 되면 Tray.Changed를 거쳐 HandleTray가 알림까지 보낸다.
            receipt.transform.SetParent(tray.transform, true);
            receipt.transform.SetPositionAndRotation(billPoint.position, billPoint.rotation);
        }

        private void HandleTray()
        {
            Sync();
            orders.NotifyTraysChanged();
        }

        private void NotifyChanged() => Changed?.Invoke();

        private void Sync()
        {
            // 영수증을 다시 주웠거나 치워졌으면 할당을 푼다.
            if (!ReferenceEquals(bill, null) && (bill == null || bill.transform.parent != tray.transform))
            {
                bill = null;
                orders.Unassign(this);
            }
            UpdateLock();
        }

        // 다음 날 주문이 지워지면 할당이 함께 사라지므로 잠금도 풀린다.
        private void UpdateLock() => tray.SetLocked(
            bill != null && bill.Order.State == OrderState.Called && orders.IsAssigned(bill.Order, this));
    }
}
