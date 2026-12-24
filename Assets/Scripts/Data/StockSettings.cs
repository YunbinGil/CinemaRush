using System;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 품목별 재고 설정. 구매 단위와 초기 재고는 모두 에셋에서 조정한다(코드에 하드코딩 금지).
    /// 옥수수는 포대 단위(컵 25회)이므로 purchaseUnit을 25로 둔다.
    /// </summary>
    [CreateAssetMenu(fileName = "StockSettings", menuName = "CinemaRush/Stock Settings")]
    public class StockSettings : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [SerializeField] private ItemData item;
            [Tooltip("1회 구매로 늘어나는 개수. 일반 재료 10, 옥수수 포대 25")]
            [SerializeField, Min(1)] private int purchaseUnit = 10;
            [Tooltip("게임 시작(1일차) 때 갖고 있는 개수")]
            [SerializeField, Min(0)] private int initialStock = 10;

            [Tooltip("1회 구매 가격(원). 0이면 관리 컴퓨터에서 팔지 않는다")]
            [SerializeField, Min(0)] private int purchasePrice;

            public ItemData Item => item;
            public int PurchaseUnit => purchaseUnit;
            public int InitialStock => initialStock;
            public int PurchasePrice => purchasePrice;
        }

        [SerializeField] private Entry[] entries;

        public Entry[] Entries => entries;
    }
}
