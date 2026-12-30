using CinemaRush.Core;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>하루가 정해진 상태가 되었는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/DayStateCondition")]
    public class DayStateCondition : StepCondition
    {
        [SerializeField] private DayState state;

        public override bool IsMet(TutorialContext context) => context.Game.State == state;

        // 마감 시각을 기다리는 단계는 바로 퇴근시켜 넘긴다.
        public override void Complete(TutorialContext context) => context.Game.EndDay();
    }
}
