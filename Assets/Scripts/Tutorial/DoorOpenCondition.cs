using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>대상의 문이나 서랍이 열려 있는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/DoorOpenCondition")]
    public class DoorOpenCondition : StepCondition
    {
        [SerializeField] private string targetId;

        public override bool IsMet(TutorialContext context)
        {
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != targetId) continue;
                if (target.TryGetComponent(out CabinetDoors doors) && doors.IsOpen) return true;
                if (target.TryGetComponent(out DrawerBox drawer) && drawer.IsOpen) return true;
            }
            return false;
        }

        public override void Complete(TutorialContext context)
        {
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != targetId) continue;
                if (target.TryGetComponent(out CabinetDoors doors)) doors.SetOpen(true);
                if (target.TryGetComponent(out DrawerBox drawer) && !drawer.IsOpen) drawer.Toggle();
            }
        }
    }
}
