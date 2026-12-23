using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>모두 맞아야 통과.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/AllCondition")]
    public class AllCondition : StepCondition
    {
        [SerializeField] private StepCondition[] conditions;

        public override bool IsMet(TutorialContext context)
        {
            foreach (var condition in conditions)
                if (!condition.IsMet(context)) return false;
            return true;
        }

        public override void Complete(TutorialContext context)
        {
            foreach (var condition in conditions)
                if (!condition.IsMet(context)) condition.Complete(context);
        }
    }
}
