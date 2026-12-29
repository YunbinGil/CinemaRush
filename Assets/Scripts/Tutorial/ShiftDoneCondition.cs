using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>1일차 근무 구간의 손님을 모두 보냈는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/ShiftDoneCondition")]
    public class ShiftDoneCondition : StepCondition
    {
        public override bool IsMet(TutorialContext context) => context.Spawner.ShiftRemaining == 0;

        public override void Complete(TutorialContext context) => context.Spawner.DebugFinishShift();
    }
}
