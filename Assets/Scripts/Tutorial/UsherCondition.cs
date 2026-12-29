using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>2일차 어셔 튜토리얼의 진행 정도.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/UsherCondition")]
    public class UsherCondition : StepCondition
    {
        public enum Milestone
        {
            AtCheckpoint,
            AllSeated,
            HasTools,
            Measured,
            Reported,
            FaultFixed,
            HasBroom,
            SeatsClean,
            LostStored,
            DayEnded,
            TemperatureFixed,
            Rechecked,
        }

        [SerializeField] private Milestone milestone;

        public override bool IsMet(TutorialContext context)
        {
            var usher = context.Usher;
            return milestone switch
            {
                Milestone.AtCheckpoint => usher.AtCheckpoint,
                Milestone.AllSeated => usher.AllSeated,
                Milestone.HasTools => usher.HasTools,
                Milestone.Measured => usher.Measured,
                Milestone.Reported => usher.Reported,
                Milestone.FaultFixed => usher.FaultFixed,
                Milestone.HasBroom => usher.HasBroom,
                Milestone.SeatsClean => usher.SeatsClean,
                Milestone.LostStored => usher.LostStored,
                Milestone.TemperatureFixed => usher.TemperatureFixed,
                Milestone.Rechecked => usher.Rechecked,
                _ => usher.DayEnded,
            };
        }

        // 자리를 옮기거나 도구를 드는 것은 다음 단계에 지장이 없어 대신 하지 않는다.
        public override void Complete(TutorialContext context)
        {
            var usher = context.Usher;
            switch (milestone)
            {
                case Milestone.Reported:
                    usher.DebugReport();
                    break;
                case Milestone.TemperatureFixed:
                    usher.DebugAdjustTemperature();
                    break;
                case Milestone.FaultFixed:
                    usher.DebugRepair();
                    break;
                case Milestone.SeatsClean:
                    usher.DebugClean();
                    break;
                case Milestone.LostStored:
                    usher.DebugStore();
                    break;
                case Milestone.DayEnded:
                    usher.DebugClockOut();
                    break;
            }
        }
    }
}
