using CinemaRush.Orders;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>튜토리얼 주문이 어디까지 진행됐는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/OrderStateCondition")]
    public class OrderStateCondition : StepCondition
    {
        private enum Stage { Accepted, Assigned, Called }

        [SerializeField] private Stage stage;

        public override bool IsMet(TutorialContext context)
        {
            var order = context.Order;
            if (order == null) return false;
            if (context.OrderClosed) return true;
            return stage switch
            {
                Stage.Accepted => order.State == OrderState.Accepted,
                Stage.Assigned => context.Orders.ZoneOf(order) != null,
                _ => false,
            };
        }

        public override void Complete(TutorialContext context)
        {
            if (context.Order == null) return;
            if (stage == Stage.Accepted)
            {
                context.Orders.Accept(context.Order);
                return;
            }
            context.EnsureZone();
            if (stage != Stage.Called) return;
            // 음료 주문은 디스펜서가 켜져 있어야 호출된다.
            foreach (var machine in CinemaRush.Kitchen.MachineReadyState.Instances) machine.PowerOn();
            context.Orders.Call(context.Order);
        }
    }
}
