using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>빌지 체크리스트를 열었는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/BillOpenCondition")]
    public class BillOpenCondition : StepCondition
    {
        public override bool IsMet(TutorialContext context) => context.OrderClosed || context.Bill.IsOpen;

        public override void Complete(TutorialContext context)
        {
            var zone = context.EnsureZone();
            if (zone != null && !context.Bill.IsOpen) context.Bill.Toggle(zone);
        }
    }
}
