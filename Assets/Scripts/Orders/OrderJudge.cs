using System.Collections.Generic;
using CinemaRush.Data;

namespace CinemaRush.Orders
{
    /// <summary>수령 판정 결과.</summary>
    public readonly struct JudgeResult
    {
        /// <summary>필수 품목이 모두 있으면 true.</summary>
        public bool Success { get; }
        /// <summary>받을 돈. 하나라도 빠지면 0.</summary>
        public int Revenue { get; }
        /// <summary>모자란 품목과 수량.</summary>
        public IReadOnlyList<(ItemData item, int count)> Missing { get; }

        public JudgeResult(int revenue, IReadOnlyList<(ItemData item, int count)> missing)
        {
            Success = missing.Count == 0;
            Revenue = Success ? revenue : 0;
            Missing = missing;
        }
    }

    /// <summary>
    /// 트레이 내용물을 주문과 견줘 매출을 정한다. 상태를 바꾸지 않는 순수 함수다.
    /// 필수 품목은 메뉴와 그 필수 부자재이고, 주문에 없는 물건은 매출에 영향을 주지 않는다.
    /// </summary>
    public static class OrderJudge
    {
        /// <param name="tray">트레이의 품목별 수량. null이면 빈 트레이로 본다.</param>
        public static JudgeResult Judge(Order order, IReadOnlyDictionary<ItemData, int> tray)
        {
            var required = new Dictionary<ItemData, int>();
            foreach (var line in order.Lines)
            foreach (var (item, count) in line.Menus())
            {
                Add(required, item, count);
                if (item.RequiredSides == null) continue;
                foreach (var side in item.RequiredSides) Add(required, side, count);
            }

            var missing = new List<(ItemData item, int count)>();
            foreach (var pair in required)
            {
                int have = 0;
                tray?.TryGetValue(pair.Key, out have);
                if (have < pair.Value) missing.Add((pair.Key, pair.Value - have));
            }
            return new JudgeResult(order.Price, missing);
        }

        private static void Add(Dictionary<ItemData, int> required, ItemData item, int count)
        {
            required.TryGetValue(item, out int sum);
            required[item] = sum + count;
        }
    }
}
