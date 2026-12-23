using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Orders
{
    /// <summary><see cref="BalanceTable"/>의 후보에서 가중치대로 골라 주문을 만든다.</summary>
    public static class OrderFactory
    {
        public static Order Create(int number, BalanceTable balance)
        {
            var pool = new List<BalanceTable.OrderCandidate>();
            foreach (var candidate in balance.Candidates)
                if (candidate.weight > 0f && (candidate.combo != null || candidate.item != null)) pool.Add(candidate);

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
