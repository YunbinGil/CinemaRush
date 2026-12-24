using System;
using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 재고 구매. 영업 중이 아니고 잔고가 충분할 때만 잔고를 빼고 재고를 늘린다.
    /// 가격과 구매 단위는 StockSettings에 있다.
    /// </summary>
    public class StockStore : MonoBehaviour
    {
        [SerializeField] private StockManager stock;
        [SerializeField] private EconomyManager economy;
        [SerializeField] private GameManager game;

        /// <summary>살 수 있는 시간인지나 잔고가 바뀌었을 때.</summary>
        public event Action Changed;

        /// <summary>영업 준비와 정산 때만 살 수 있다.</summary>
        public bool IsOpenForPurchase => game.State != DayState.Open;

        public int Balance => economy.Balance;

        private void OnEnable()
        {
            game.OnStateChanged += HandleState;
            economy.Changed += Notify;
        }

        private void OnDisable()
        {
            game.OnStateChanged -= HandleState;
            economy.Changed -= Notify;
        }

        /// <summary>품목별 묶음 수를 모두 산 값(원).</summary>
        public int PriceOf(IReadOnlyDictionary<ItemData, int> order)
        {
            int total = 0;
            foreach (var line in order) total += stock.GetPurchasePrice(line.Key) * line.Value;
            return total;
        }

        /// <summary>담은 것을 한 번에 산다. 영업 중이거나 잔고가 모자라면 아무것도 사지 않고 false.</summary>
        public bool TryBuy(IReadOnlyDictionary<ItemData, int> order)
        {
            if (!IsOpenForPurchase || !economy.TrySpend(MoneySource.Supplies, PriceOf(order))) return false;
            foreach (var line in order) stock.Buy(line.Key, line.Value);
            return true;
        }

        private void HandleState(DayState state) => Notify();

        private void Notify() => Changed?.Invoke();
    }
}
