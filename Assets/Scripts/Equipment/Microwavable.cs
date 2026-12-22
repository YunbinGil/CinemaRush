using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>전자레인지에 돌릴 수 있는 물건.</summary>
    public interface IMicrowavable
    {
        CookRecipe MicrowaveRecipe { get; }
    }

    /// <summary>핫도그 빵처럼 전자레인지에 넣는 재료 프리팹에 붙인다.</summary>
    public class Microwavable : MonoBehaviour, IMicrowavable
    {
        [SerializeField] private CookRecipe recipe;

        public CookRecipe MicrowaveRecipe => recipe;
    }
}
