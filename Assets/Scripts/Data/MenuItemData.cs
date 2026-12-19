using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 매점 메뉴 한 품목. <see cref="ItemData"/>(id, 이름, 종류, 프리팹)에 가격·조리시간·해금 단계를 더한다.
    /// 메뉴도 손에 들고 트레이에 올리므로 인벤토리·재고는 ItemData로 다룬다.
    /// </summary>
    [CreateAssetMenu(fileName = "Menu_", menuName = "CinemaRush/Menu Item Data")]
    public class MenuItemData : ItemData
    {
        [SerializeField] private MenuCategory category;
        [SerializeField, Min(0)] private int price;
        [Tooltip("현실 초. 즉시 제공이면 0.")]
        [SerializeField, Min(0f)] private float cookSeconds;
        [Tooltip("필수 부자재(소스, 용기, 꼬챙이 등)")]
        [SerializeField] private ItemData[] requiredSides;
        [SerializeField] private UnlockTier tier;

        public MenuCategory Category => category;
        public int Price => price;
        public float CookSeconds => cookSeconds;
        public ItemData[] RequiredSides => requiredSides;
        public UnlockTier Tier => tier;
    }
}
