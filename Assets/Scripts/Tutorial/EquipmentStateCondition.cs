using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>대상 설비 중 하나가 정한 상태인지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/EquipmentStateCondition")]
    public class EquipmentStateCondition : StepCondition
    {
        [SerializeField] private string targetId;
        [SerializeField] private EquipState[] states;
        [Tooltip("디버그로 대신 돌릴 때 넣는 재료")]
        [SerializeField] private CinemaRush.Data.ItemData ingredient;

        public override bool IsMet(TutorialContext context)
        {
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != targetId) continue;
                var equipment = target.GetComponentInParent<Equipment>();
                if (equipment != null && System.Array.IndexOf(states, equipment.State) >= 0) return true;
            }
            return false;
        }

        public override void Complete(TutorialContext context)
        {
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != targetId) continue;
                var equipment = target.GetComponentInParent<Equipment>();
                if (equipment is FryerBasket basket)
                {
                    context.RemoveOne(ingredient);
                    basket.DebugStartCooking(ingredient);
                }
                else if (equipment is Microwave microwave)
                {
                    context.RemoveOne(ingredient);
                    microwave.DebugStartCooking(ingredient);
                }
                else continue;
                return;
            }
        }
    }
}
