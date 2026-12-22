using System.Collections.Generic;
using CinemaRush.Data;

namespace CinemaRush.Orders
{
    /// <summary>주문 내역과 트레이 내용물을 견줘 빌지 체크리스트를 만든다.</summary>
    public static class OrderChecklist
    {
        public struct Row
        {
            public string Name;
            public bool Indented;
            /// <summary>콤보 이름 줄. 낱개 수량이 없다.</summary>
            public bool IsCombo;
            public int Need;
            public int Have;
            public bool Done;
        }

        /// <summary>
        /// 위에서부터 <paramref name="rows"/>를 채우고, 같은 품목이 여러 줄에 있으면 윗줄부터 수량을 나눠 준다.
        /// 주문보다 많거나 주문에 없는 것은 <paramref name="extras"/>에 담는다. tray가 null이면 수량만 적는다.
        /// </summary>
        public static void Build(Order order, IReadOnlyDictionary<ItemData, int> tray,
            List<Row> rows, List<(ItemData item, int count)> extras)
        {
            rows.Clear();
            extras.Clear();
            var left = new Dictionary<ItemData, int>();
            if (tray != null)
                foreach (var pair in tray) left[pair.Key] = pair.Value;

            var sides = new List<(ItemData side, int count)>();
            foreach (var line in order.Lines)
            {
                int header = rows.Count;
                if (line.Combo != null) rows.Add(new Row { Name = line.DisplayName, IsCombo = true, Need = line.Count });

                sides.Clear();
                bool complete = true;
                foreach (var (item, count) in line.Menus())
                {
                    complete &= Add(rows, left, item, count, line.Combo != null);
                    if (item.RequiredSides == null) continue;
                    foreach (var side in item.RequiredSides) sides.Add((side, count));
                }
                foreach (var (side, count) in sides) complete &= Add(rows, left, side, count, true);

                if (line.Combo == null) continue;
                Row combo = rows[header];
                combo.Done = complete;
                rows[header] = combo;
            }

            foreach (var pair in left)
                if (pair.Value > 0) extras.Add((pair.Key, pair.Value));
        }

        private static bool Add(List<Row> rows, Dictionary<ItemData, int> left, ItemData item, int need, bool indented)
        {
            left.TryGetValue(item, out int available);
            int have = available < need ? available : need;
            if (have > 0) left[item] = available - have;

            bool done = have >= need;
            rows.Add(new Row { Name = item.DisplayName, Indented = indented, Need = need, Have = have, Done = done });
            return done;
        }
    }
}
