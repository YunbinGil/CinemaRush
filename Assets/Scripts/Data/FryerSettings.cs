using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>튀김기 바구니 움직임과 기름 끓는 세기. 조리 시간은 <see cref="CookRecipe"/>가 갖는다.</summary>
    [CreateAssetMenu(fileName = "FryerSettings", menuName = "CinemaRush/Fryer Settings")]
    public class FryerSettings : ScriptableObject
    {
        [Tooltip("바구니가 기름에 잠기며 내려가는 거리(m)")]
        [SerializeField, Min(0f)] private float basketDropDepth = 0.13f;
        [Tooltip("바구니가 내려가거나 올라오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float basketMoveSeconds = 0.5f;
        [Tooltip("조리 중인 바구니 주변이 끓는 세기")]
        [SerializeField, Range(0f, 1f)] private float cookingBoil = 1f;

        public float BasketDropDepth => basketDropDepth;
        public float BasketMoveSeconds => basketMoveSeconds;
        public float CookingBoil => cookingBoil;
    }
}
