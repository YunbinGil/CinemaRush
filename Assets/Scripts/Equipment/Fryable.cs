using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>튀김기에 넣을 수 있는 물건.</summary>
    public interface IFryable
    {
        CookRecipe FryRecipe { get; }
    }

    /// <summary>생소시지처럼 튀김기에 넣는 재료 프리팹에 붙인다.</summary>
    public class Fryable : MonoBehaviour, IFryable
    {
        [SerializeField] private CookRecipe recipe;

        public CookRecipe FryRecipe => recipe;
    }
}
