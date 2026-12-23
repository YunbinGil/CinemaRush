using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>하나라도 맞으면 통과. 이미 다음 일을 해 버린 경우에 막히지 않게 할 때 쓴다.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/AnyCondition")]
    public class AnyCondition : StepCondition
    {
        [SerializeField] private StepCondition[] conditions;

        public override bool IsMet(TutorialContext context)
        {
            foreach (var condition in conditions)
                if (condition.IsMet(context)) return true;
            return false;
        }

        // 첫 번째가 이 단계에서 시키는 행동이고, 나머지는 앞질러 해 둔 경우다.
        public override void Complete(TutorialContext context) => conditions[0].Complete(context);
    }
}
