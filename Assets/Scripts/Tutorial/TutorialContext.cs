using CinemaRush.Core;
using CinemaRush.Customers;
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
    /// <summary>조건이 읽는 씬의 상태. <see cref="TutorialManager"/>가 채운다.</summary>
    public partial class TutorialContext
    {
        public GameManager Game;
        public OrderManager Orders;
        public PlayerHands Hands;
        public Popper Popper;
        public BillUI Bill;
        public BossIntro Boss;
        public AttendanceMachine Machine;
        public AttendanceUI Attendance;
        public ItemData NameTagItem;
        public UsherTraining Usher;
        public CustomerSpawner Spawner;

        /// <summary>튜토리얼 주문. 아직 만들기 전이면 null.</summary>
        public Order Order;
        /// <summary>지금 단계에 머문 시간(초).</summary>
        public float StepElapsed;
        /// <summary>튜토리얼 중에 팝콘이 한 번이라도 탔는지.</summary>
        public bool PopcornBurnt;

        /// <summary>주문을 호출했거나 이미 손님이 받아 갔는지. 그 뒤에는 트레이를 바꿀 수 없다.</summary>
        public bool OrderClosed =>
            Order != null && (Order.State == OrderState.Called || !Contains(Order));

        private bool Contains(Order order)
        {
            foreach (var other in Orders.Orders)
                if (other == order) return true;
            return false;
        }

        /// <summary>손(두 칸)과 월드에 있는 <paramref name="item"/>의 수.</summary>
        public int CountItems(ItemData item)
        {
            int count = 0;
            foreach (var pickup in Object.FindObjectsByType<ItemPickup>())
                if (pickup.Item == item) count++;
            // 서브칸의 물건은 꺼져 있어 위에서 빠진다.
            var sub = Hands.Inventory.SubSlot;
            if (sub != null && sub.Data == item && !sub.View.activeInHierarchy) count++;
            return count;
        }

        /// <summary>주문이 필요로 하는 <paramref name="item"/>의 수(필수 부자재 포함).</summary>
        public int Required(ItemData item)
        {
            if (Order == null) return 0;
            int count = 0;
            foreach (var line in Order.Lines)
            foreach (var (menu, amount) in line.Menus())
            {
                if (menu == item) count += amount;
                if (menu.RequiredSides == null) continue;
                foreach (var side in menu.RequiredSides)
                    if (side == item) count += amount;
            }
            return count;
        }
    }
}
