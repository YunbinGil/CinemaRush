using System.Collections.Generic;
using System.Text;
using CinemaRush.Data;

namespace CinemaRush.Orders
{
    /// <summary>
    /// 주문 내역을 모니터·영수증·빌지가 함께 쓰는 TMP 문자열로 만든다. 수량은 오른쪽 열에 맞춘다.
    /// </summary>
    public static class OrderText
    {
        private const string CountColumn = "<pos=88%>";

        public static string Lines(Order order)
        {
            var text = new StringBuilder();
            var sides = new List<(ItemData side, int count)>();

            foreach (var line in order.Lines)
            {
                Append(text, "", line.DisplayName, line.Count);
                sides.Clear();
                foreach (var (item, count) in line.Menus())
                {
                    if (line.Combo != null) Append(text, " ㄴ ", item.DisplayName, count);
                    if (item.RequiredSides == null) continue;
                    foreach (var side in item.RequiredSides) sides.Add((side, count));
                }
                foreach (var (side, count) in sides) Append(text, " ㄴ ", side.DisplayName, count);
            }
            return text.ToString();
        }

        /// <summary>아직 호출하지 않은 주문을 메뉴별 수량으로 합친다. 콤보는 풀어서 센다.</summary>
        public static string Totals(IReadOnlyList<Order> orders)
        {
            var names = new List<string>();
            var counts = new Dictionary<string, int>();
            foreach (var order in orders)
            {
                if (order.State == OrderState.Called) continue;
                foreach (var line in order.Lines)
                foreach (var (item, count) in line.Menus())
                {
                    if (!counts.ContainsKey(item.DisplayName)) names.Add(item.DisplayName);
                    counts.TryGetValue(item.DisplayName, out int sum);
                    counts[item.DisplayName] = sum + count;
                }
            }
            names.Sort(System.StringComparer.Ordinal);

            var text = new StringBuilder();
            foreach (var name in names) Append(text, "", name, counts[name]);
            return text.ToString();
        }

        private static void Append(StringBuilder text, string indent, string name, int count)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append(indent).Append(name).Append(CountColumn).Append(count);
        }
    }
}
