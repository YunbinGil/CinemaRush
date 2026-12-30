using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Orders
{
    /// <summary>
    /// 주문 후보에서 가중치대로 골라 주문을 만든다. 콤보 수를 먼저 정하고 단품을 붙인다.
    /// 잠긴 차수와 주문을 막은 메뉴·콤보는 빼고, 곧 입장하는 영화의 등급에 따라 경향이 달라진다.
    /// </summary>
    public static class OrderFactory
    {
        /// <summary>주문을 받을 수 있는 메뉴가 하나도 없으면 null.</summary>
        public static Order Create(int number, BalanceTable balance, BalanceTable.OrderCandidate[] candidates, SalesBlock block,
            MovieRating? rating = null, int? forcedCombos = null)
        {
            var combos = new List<BalanceTable.OrderCandidate>();
            var singles = new List<BalanceTable.OrderCandidate>();
            foreach (var candidate in candidates)
            {
                if (candidate.weight <= 0f || !IsOnSale(candidate, block)) continue;
                var entry = candidate;
                if (rating == MovieRating.Adult && entry.item != null && entry.item == balance.AdultBoostItem)
                    entry.weight *= balance.AdultBoost;
                if (entry.combo != null) combos.Add(entry);
                else singles.Add(entry);
            }
            if (combos.Count == 0 && singles.Count == 0) return null;

            var lines = new List<OrderLine>();
            var used = new HashSet<MenuItemData>();
            int items = 0;

            int comboCount = forcedCombos ?? PickComboCount(balance.ComboCountWeights(rating == MovieRating.All));
            if (singles.Count == 0) comboCount = Mathf.Max(1, comboCount);
            // 콤보가 두 개면 서로 다른 콤보를 고른다. 팔 콤보가 하나뿐이면 그것을 두 개 담는다.
            bool twin = comboCount == 2 && combos.Count == 1;
            for (int i = 0; i < comboCount && combos.Count > 0; i++)
            {
                var picked = Take(combos);
                int size = SizeOf(picked.combo);
                int count = twin && picked.maxCount >= 2 ? 2 : 1;
                while (count > 1 && items + size * count > balance.MaxItemsPerOrder) count--;
                // 첫 줄은 상한보다 커도 담는다.
                if (lines.Count > 0 && items + size * count > balance.MaxItemsPerOrder) continue;
                items += size * count;
                lines.Add(new OrderLine(picked.combo, count));
                foreach (var part in picked.combo.Parts) used.Add(part.item);
            }

            // 콤보에 든 품목은 단품으로 더하지 않는다.
            singles.RemoveAll(single => used.Contains(single.item));
            int wanted = lines.Count == 0 ? Random.Range(balance.MinLines, balance.MaxLines + 1)
                : comboCount == 1 && Random.value < balance.ExtraSingleChance ? 1
                : 0;
            // 같은 품목이 두 줄로 나오지 않도록 뽑은 후보는 뺀다.
            while (wanted > 0 && singles.Count > 0 && (lines.Count == 0 || items < balance.MaxItemsPerOrder))
            {
                var picked = Take(singles);
                int count = picked.minCount;
                if (picked.maxCount > count && Random.value < balance.DoubleCountChance) count++;
                count = Mathf.Max(1, Mathf.Min(count, balance.MaxItemsPerOrder - items));
                items += count;
                lines.Add(new OrderLine(picked.item, count));
                wanted--;
            }

            int price = 0;
            foreach (var line in lines) price += line.Price;
            return new Order(number, lines, balance.PatienceFor(price));
        }

        private static int PickComboCount(Vector3 weights)
        {
            float roll = Random.value * (weights.x + weights.y + weights.z);
            if (roll < weights.x) return 0;
            return roll < weights.x + weights.y ? 1 : 2;
        }

        private static int SizeOf(ComboData combo)
        {
            int size = 0;
            foreach (var part in combo.Parts) size += part.count;
            return size;
        }

        private static bool IsOnSale(BalanceTable.OrderCandidate candidate, SalesBlock block)
        {
            if (candidate.combo != null)
                return MenuUnlocks.IsUnlocked(candidate.combo) && (block == null || block.BlockerOf(candidate.combo) == null);
            return candidate.item != null && MenuUnlocks.IsUnlocked(candidate.item) && (block == null || block.BlockerOf(candidate.item) == null);
        }

        private static BalanceTable.OrderCandidate Take(List<BalanceTable.OrderCandidate> pool)
        {
            float total = 0f;
            foreach (var candidate in pool) total += candidate.weight;

            float roll = Random.value * total;
            int index = 0;
            while (index < pool.Count - 1 && roll >= pool[index].weight) roll -= pool[index++].weight;

            var picked = pool[index];
            pool.RemoveAt(index);
            return picked;
        }
    }
}
