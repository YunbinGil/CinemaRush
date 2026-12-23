using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>손의 메인 칸에 이 품목을 들고 있는지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/HeldItemCondition")]
    public class HeldItemCondition : StepCondition
    {
        [SerializeField] private ItemData item;

        [Tooltip("켜면 들고 있지 않을 때 통과")]
        [SerializeField] private bool negate;

        public override bool IsMet(TutorialContext context)
        {
            var main = context.Hands.Inventory.MainSlot;
            return (main != null && main.Data == item) != negate;
        }

        public override void Complete(TutorialContext context)
        {
            if (negate) context.PutDownMain();
            else context.Give(item);
        }
    }
}
