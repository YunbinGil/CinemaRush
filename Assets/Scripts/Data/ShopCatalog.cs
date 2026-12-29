using System;
using UnityEngine;

namespace CinemaRush.Data
{
    public enum ShopCategory
    {
        Theater,
        Equipment,
        Upgrade,
        Staff,
    }

    /// <summary>관리 컴퓨터에서 파는 것(상영관·장비·업그레이드·알바). 영화 판권 값은 <see cref="MovieData"/>에 있다.</summary>
    [CreateAssetMenu(fileName = "ShopCatalog", menuName = "CinemaRush/Shop Catalog")]
    public class ShopCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public ShopCategory category;
            [Tooltip("장비 이름은 MenuUnlockTable의 필요 기기 이름과 같아야 한다")]
            public string title;
            [TextArea] public string effect;
            [Min(0)] public int price;
            [Tooltip("알바의 하루 일급. 가격 대신 보여 준다")]
            [Min(0)] public int dailyWage;
            public Sprite picture;
            [Tooltip("업그레이드가 속한 장비의 id. 업그레이드 이름에는 장비 이름을 붙이지 않는다")]
            public string machine;
            [Tooltip("기능이 준비된 것만 켠다. 꺼져 있으면 '준비 중'으로 보이고 살 수 없다")]
            public bool available;
            [Tooltip("처음부터 갖고 있다")]
            public bool ownedAtStart;
            [Tooltip("상영관이면 관 번호(0이 1관)")]
            [Min(0)] public int room;
        }

        [SerializeField] private Entry[] entries;

        public Entry[] Entries => entries;
    }
}
