using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>대상 머신이 모두 전원·예열을 마쳤는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/MachineReadyCondition")]
    public class MachineReadyCondition : StepCondition
    {
        [SerializeField] private string targetId;

        public override bool IsMet(TutorialContext context)
        {
            bool found = false;
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != targetId) continue;
                var state = target.GetComponentInParent<MachineReadyState>();
                if (state == null) continue;
                if (!state.IsPoweredOn) return false;
                found = true;
            }
            return found;
        }

        public override void Complete(TutorialContext context)
        {
            foreach (var target in TutorialTarget.Instances)
            {
                if (target.Id != targetId) continue;
                var state = target.GetComponentInParent<MachineReadyState>();
                if (state != null) state.PowerOn();
            }
        }
    }
}
