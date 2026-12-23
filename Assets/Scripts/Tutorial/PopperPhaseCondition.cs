using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>팝퍼기가 정한 단계 중 하나인지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/PopperPhaseCondition")]
    public class PopperPhaseCondition : StepCondition
    {
        [SerializeField] private PopperPhase[] phases;

        public override bool IsMet(TutorialContext context) =>
            System.Array.IndexOf(phases, context.Popper.Phase) >= 0;

        // 목록의 첫 번째가 이 단계에서 도달해야 하는 상태다.
        public override void Complete(TutorialContext context)
        {
            var main = context.Hands.Inventory.MainSlot;
            if (phases[0] == PopperPhase.Loaded && main != null && main.View.TryGetComponent(out CornCup cup)) cup.Empty();
            context.Popper.DebugSetPhase(phases[0]);
        }
    }
}
