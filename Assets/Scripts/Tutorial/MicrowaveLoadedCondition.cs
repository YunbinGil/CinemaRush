using UnityEngine;
using CinemaRush.Kitchen;

namespace CinemaRush.Tutorial
{
    /// <summary>전자레인지에 음식을 넣고 문을 닫았는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/MicrowaveLoadedCondition")]
    public class MicrowaveLoadedCondition : StepCondition
    {
        [SerializeField] private string targetId;
        [Tooltip("디버그로 대신 넣는 재료")]
        [SerializeField] private CinemaRush.Data.ItemData ingredient;

        public override bool IsMet(TutorialContext context)
        {
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != targetId) continue;
                var microwave = target.GetComponentInParent<Microwave>();
                if (microwave != null && microwave.HasFood && !microwave.IsDoorOpen) return true;
            }
            return false;
        }

        public override void Complete(TutorialContext context)
        {
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != targetId) continue;
                var microwave = target.GetComponentInParent<Microwave>();
                if (microwave == null) continue;
                context.RemoveOne(ingredient);
                microwave.DebugLoad(ingredient);
                return;
            }
        }
    }
}
