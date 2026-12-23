using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>재고 더미가 남은 재고를 몇 개까지 쌓아 보여 줄지 정한다.</summary>
    [CreateAssetMenu(fileName = "StockPileSettings", menuName = "CinemaRush/Stock Pile Settings")]
    public class StockPileSettings : ScriptableObject
    {
        [Tooltip("재고가 이 개수 이상이면 더미 전체를 보여 준다")]
        [SerializeField, Min(1)] private int fullMin = 11;
        [Tooltip("재고가 이 개수 이상(전체 기준 미만)이면 더미 일부만 보여 준다. 그보다 적으면 실제 개수만큼")]
        [SerializeField, Min(1)] private int partialMin = 4;
        [Tooltip("일부만 보여 줄 때의 비율")]
        [SerializeField, Range(0f, 1f)] private float partialRatio = 0.3f;

        /// <summary>재고 <paramref name="stock"/>개일 때 <paramref name="pieces"/>조각짜리 더미에서 보일 조각 수.</summary>
        public int VisibleCount(int stock, int pieces)
        {
            if (stock >= fullMin) return pieces;
            if (stock >= partialMin) return Mathf.Max(Mathf.Min(partialMin, pieces), Mathf.RoundToInt(pieces * partialRatio));
            return Mathf.Clamp(stock, 0, pieces);
        }
    }
}
