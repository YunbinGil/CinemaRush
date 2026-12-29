using CinemaRush.Kitchen;
using CinemaRush.Core;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>영업을 시작했는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/DayOpenCondition")]
    public class DayOpenCondition : StepCondition
    {
        public override bool IsMet(TutorialContext context) => context.Game.State == DayState.Open;

        public override void Complete(TutorialContext context)
        {
            foreach (var machine in MachineReadyState.Instances) machine.PowerOn();
            context.Game.StartDay(skipPrepCheck: true);
        }
    }
}
