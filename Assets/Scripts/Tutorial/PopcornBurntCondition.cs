using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>팝콘이 탔는지. cleaned를 켜면 탄 팝콘을 청소까지 마쳤는지 본다.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/PopcornBurntCondition")]
    public class PopcornBurntCondition : StepCondition
    {
        [SerializeField] private bool cleaned;

        public override bool IsMet(TutorialContext context)
        {
            if (!context.PopcornBurnt) return false;
            var phase = context.Popper.Phase;
            return !cleaned || (phase != PopperPhase.Burnt && phase != PopperPhase.Cleaning);
        }

        public override void Complete(TutorialContext context)
        {
            if (!context.PopcornBurnt) context.Popper.DebugSpawnBurnt();
            if (cleaned) context.Popper.DebugClean();
        }
    }
}
