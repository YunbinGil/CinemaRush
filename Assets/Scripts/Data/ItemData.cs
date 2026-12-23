using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 손에 들 수 있는 모든 것(부자재, 컵, 용기, 완성 메뉴)의 공통 정의.
    /// 메뉴 품목은 <see cref="MenuItemData"/>가 이 클래스를 상속해 가격·조리 정보를 더한다.
    /// </summary>
    [CreateAssetMenu(fileName = "Item_", menuName = "CinemaRush/Item Data")]
    public class ItemData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private ItemKind kind;
        [Tooltip("true면 손에 든 채 검사(살펴보기)할 수 있다.")]
        [SerializeField] private bool canInspect;
        [SerializeField] private GameObject prefab;
        [Tooltip("인벤토리 슬롯에 띄우는 그림")]
        [SerializeField] private Sprite icon;

        public string Id => id;
        public string DisplayName => displayName;
        public ItemKind Kind => kind;
        public bool CanInspect => canInspect;
        public GameObject Prefab => prefab;
        public Sprite Icon => icon;
    }
}
