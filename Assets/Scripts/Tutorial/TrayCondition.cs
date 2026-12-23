using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>주문 트레이에 이 품목들이 주문 수만큼 올라갔는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/TrayCondition")]
    public class TrayCondition : StepCondition
    {
        [SerializeField] private ItemData[] items;

        public override bool IsMet(TutorialContext context)
        {
            if (context.OrderClosed) return true;
            if (context.Order == null) return false;
            var contents = context.Orders.ContentsOf(context.Order);
            foreach (var item in items)
            {
                contents.TryGetValue(item, out int count);
                if (count < context.Required(item)) return false;
            }
            return true;
        }

        public override void Complete(TutorialContext context)
        {
            foreach (var item in items) context.FillTray(item);
        }
    }
}
