using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Orders
{
    /// <summary>주문 후보에서 가중치대로 골라 주문을 만든다. 잠긴 차수와 주문을 막은 메뉴·콤보는 뺀다.</summary>
    public static class OrderFactory
    {
        /// <summary>주문을 받을 수 있는 메뉴가 하나도 없으면 null.</summary>
        public static Order Create(int number, BalanceTable balance, BalanceTable.OrderCandidate[] candidates, SalesBlock block)
        {
            var pool = new List<BalanceTable.OrderCandidate>();
            foreach (var candidate in candidates)
                if (candidate.weight > 0f && IsOnSale(candidate, block)) pool.Add(candidate);
            if (pool.Count == 0) return null;

            var lines = new List<OrderLine>();
            int wanted = Random.Range(balance.MinLines, balance.MaxLines + 1);
            // 같은 품목이 두 줄로 나오지 않도록 뽑은 후보는 뺀다.
            while (lines.Count < wanted && pool.Count > 0)
            {
                var picked = Take(pool);
                int count = Random.Range(picked.minCount, Mathf.Max(picked.minCount, picked.maxCount) + 1);
                lines.Add(picked.combo != null ? new OrderLine(picked.combo, count) : new OrderLine(picked.item, count));
            }
            int price = 0;
            foreach (var line in lines) price += line.Price;
            return new Order(number, lines, balance.PatienceFor(price));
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
