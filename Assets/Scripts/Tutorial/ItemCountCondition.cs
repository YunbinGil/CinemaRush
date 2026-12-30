using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>손과 월드에 있는 품목 수가 범위 안인지.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Tutorial/ItemCountCondition")]
    public class ItemCountCondition : StepCondition
    {
        [SerializeField] private ItemData item;
        [SerializeField, Min(0)] private int min = 1;
        [Tooltip("음수면 제한 없음")]
        [SerializeField] private int max = -1;
        [Tooltip("디버그로 대신 만들 때 하나씩 없애는 재료")]
        [SerializeField] private ItemData[] consumes = System.Array.Empty<ItemData>();

        public override bool IsMet(TutorialContext context)
        {
            int count = context.CountItems(item);
            return count >= min && (max < 0 || count <= max);
        }

        public override void Complete(TutorialContext context)
        {
            while (max >= 0 && context.CountItems(item) > max)
                if (!context.RemoveOne(item)) break;

            for (int i = context.CountItems(item); i < min; i++)
            {
                if (consumes.Length == 1 && context.Unwrap(consumes[0], item)) continue;
                foreach (var ingredient in consumes) context.RemoveOne(ingredient);
                context.GiveNew(item);
            }
        }
    }
}
