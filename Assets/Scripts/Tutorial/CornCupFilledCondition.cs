using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>손에 가득 찬 옥수수 컵을 들고 있는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/CornCupFilledCondition")]
    public class CornCupFilledCondition : StepCondition
    {
        public override bool IsMet(TutorialContext context)
        {
            var main = context.Hands.Inventory.MainSlot;
            return main != null && main.View.TryGetComponent(out CornCup cup) && cup.IsFilled;
        }

        public override void Complete(TutorialContext context)
        {
            var cup = Object.FindAnyObjectByType<CornCup>(FindObjectsInactive.Include);
            if (cup == null) return;
            var held = context.Give(cup.GetComponent<ItemPickup>().Item);
            if (held.View.TryGetComponent(out CornCup inHand)) inHand.Fill();
        }
    }
}
