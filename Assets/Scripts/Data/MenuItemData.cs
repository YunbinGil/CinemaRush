using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 매점 메뉴 한 품목. <see cref="ItemData"/>(id, 이름, 종류, 프리팹)에 가격·조리법·해금 단계를 더한다.
    /// 메뉴도 손에 들고 트레이에 올리므로 인벤토리·재고는 ItemData로 다룬다.
    /// </summary>
    [CreateAssetMenu(fileName = "Menu_", menuName = "CinemaRush/Menu Item Data")]
    public class MenuItemData : ItemData
    {
        [SerializeField] private MenuCategory category;
        [SerializeField, Min(0)] private int price;
        [Tooltip("이 메뉴를 만들 때 거치는 조리법. 즉시 제공이면 비워 둔다")]
        [SerializeField] private CookRecipe[] cookRecipes;
        [Tooltip("필수 부자재(소스, 용기, 꼬챙이 등)")]
        [SerializeField] private ItemData[] requiredSides;
        [Tooltip("만들 때 재고에서 나가는 품목(재료·용기·소스). 하나라도 주문을 막으면 이 메뉴와 이 메뉴가 든 콤보는 새 주문에 나오지 않는다")]
        [SerializeField] private ItemData[] stockItems;
        [SerializeField] private UnlockTier tier;

        public MenuCategory Category => category;
        public int Price => price;
        public CookRecipe[] CookRecipes => cookRecipes;

        /// <summary>조리 시간(초). 설비가 병렬로 돌아가므로 가장 오래 걸리는 조리법의 시간이다. 조리법이 없으면 0.</summary>
        public float CookSeconds
        {
            get
            {
                float longest = 0f;
                if (cookRecipes == null) return longest;
                foreach (var recipe in cookRecipes)
                    if (recipe != null) longest = Mathf.Max(longest, recipe.CookSeconds);
                return longest;
            }
        }
        public ItemData[] RequiredSides => requiredSides;
        public ItemData[] StockItems => stockItems;
        public UnlockTier Tier => tier;
    }
}
