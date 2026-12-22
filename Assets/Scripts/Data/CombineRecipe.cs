using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>두 물건을 합쳐 하나를 만드는 조합(예: 데운 빵 + 익은 소시지 = 핫도그).</summary>
    [CreateAssetMenu(fileName = "Combine_", menuName = "CinemaRush/Combine Recipe")]
    public class CombineRecipe : ScriptableObject
    {
        [Tooltip("바탕이 되는 물건. 결과물은 이 물건이 있던 자리(손 또는 바닥)에 생긴다")]
        [SerializeField] private ItemData baseItem;
        [Tooltip("바탕에 더하는 물건")]
        [SerializeField] private ItemData addition;
        [SerializeField] private ItemData result;
        [Tooltip("호버 UI에 표시할 설명")]
        [SerializeField] private string description = "합치기";

        public ItemData BaseItem => baseItem;
        public ItemData Addition => addition;
        public ItemData Result => result;
        public string Description => description;
    }
}
