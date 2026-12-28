using CinemaRush.Core;
using CinemaRush.Intro;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>첫 출근 도입부(#1~#6)의 진행 정도.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/IntroCondition")]
    public class IntroCondition : StepCondition
    {
        public enum Milestone
        {
            Replied,
            MachineViewed,
            ProfileSet,
            ClockedIn,
            BadgeReceived,
            BadgeWorn,
        }

        [SerializeField] private Milestone milestone;

        public override bool IsMet(TutorialContext context) => milestone switch
        {
            Milestone.Replied => context.Boss.Replied,
            Milestone.MachineViewed => context.Machine.Viewed,
            Milestone.ProfileSet => PlayerProfile.Exists,
            Milestone.ClockedIn => context.Machine.ClockedIn,
            Milestone.BadgeReceived => context.Boss.BadgeReceived,
            _ => NameTag.Worn,
        };

        public override void Complete(TutorialContext context)
        {
            switch (milestone)
            {
                case Milestone.Replied:
                    context.Boss.Reply();
                    break;
                case Milestone.MachineViewed:
                    context.Machine.MarkViewed();
                    break;
                case Milestone.ProfileSet:
                    context.Attendance.UseDefaults();
                    break;
                case Milestone.ClockedIn:
                    context.Machine.ClockIn();
                    break;
                case Milestone.BadgeReceived:
                    context.GiveNew(context.NameTagItem);
                    context.Boss.MarkBadgeReceived();
                    break;
                default:
                    context.Give(context.NameTagItem).View.GetComponent<NameTag>().Use(null);
                    break;
            }
        }
    }
}
