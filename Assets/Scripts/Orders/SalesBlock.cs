using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Orders
{
    /// <summary>
    /// 품절 주문 차단. 재고가 없는 품목만 막을 수 있고, 막은 품목이 들어가는 메뉴와 콤보는 새 주문에 나오지 않는다.
    /// 재고가 다시 생기면 차단이 저절로 풀린다. 이미 들어온 주문은 건드리지 않는다.
    /// </summary>
    public class SalesBlock : MonoBehaviour
    {
        [SerializeField] private StockManager stock;

        private readonly HashSet<ItemData> blocked = new HashSet<ItemData>();

        /// <summary>막거나 푼 품목이 생겼을 때.</summary>
        public event Action Changed;

        private void OnEnable() => stock.OnStockChanged += HandleStock;

        private void OnDisable() => stock.OnStockChanged -= HandleStock;

        public bool IsBlocked(ItemData item) => blocked.Contains(item);

        /// <summary>품목의 주문을 막거나 푼다. 재고가 남은 품목은 막을 수 없다.</summary>
        public void SetBlocked(ItemData item, bool block)
        {
            if (item == null || (block && stock.GetCount(item) > 0)) return;
            if (block ? blocked.Add(item) : blocked.Remove(item)) Changed?.Invoke();
        }

        /// <summary>이 메뉴에 들어가는 품목 중 막힌 것. 주문을 받을 수 있으면 null.</summary>
        public ItemData BlockerOf(MenuItemData menu)
        {
            if (menu.StockItems == null) return null;
            foreach (var item in menu.StockItems)
                if (blocked.Contains(item)) return item;
            return null;
        }

        /// <summary>콤보 구성에 들어가는 품목 중 막힌 것. 주문을 받을 수 있으면 null.</summary>
        public ItemData BlockerOf(ComboData combo)
        {
            foreach (var part in combo.Parts)
            {
                var item = BlockerOf(part.item);
                if (item != null) return item;
            }
            return null;
        }

        private void HandleStock(ItemData item, int count)
        {
            if (count > 0 && blocked.Remove(item)) Changed?.Invoke();
        }
    }
}
