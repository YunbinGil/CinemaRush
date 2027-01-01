using System;
using System.Collections.Generic;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 품목별 재고 개수를 관리한다. 조리를 시작하는 쪽이 <see cref="TryConsume"/>이 false면 시작하지 않는다.
    /// 구매 단위와 초기 재고는 StockSettings에서 읽는다. 재고는 일차가 바뀌어도 유지된다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class StockManager : MonoBehaviour
    {
        public static StockManager Instance { get; private set; }

        [SerializeField] private StockSettings settings;

        private readonly Dictionary<ItemData, int> stock = new();
        private readonly Dictionary<ItemData, int> purchaseUnits = new();
        private readonly Dictionary<ItemData, int> purchasePrices = new();
        private readonly List<ItemData> purchasables = new();

        /// <summary>재고가 바뀔 때 품목과 바뀐 뒤 개수를 넘겨 호출한다.</summary>
        public event Action<ItemData, int> OnStockChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            Init();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Init()
        {
            stock.Clear();
            purchaseUnits.Clear();
            purchasePrices.Clear();
            purchasables.Clear();
            if (settings == null || settings.Entries == null) return;

            foreach (var entry in settings.Entries)
            {
                if (entry.Item == null) continue;
                if (stock.ContainsKey(entry.Item))
                {
                    Debug.LogWarning($"재고 설정에 중복된 품목: {entry.Item.name}", this);
                    continue;
                }
                stock[entry.Item] = entry.InitialStock;
                purchaseUnits[entry.Item] = entry.PurchaseUnit;
                purchasePrices[entry.Item] = entry.PurchasePrice;
                if (entry.PurchasePrice > 0) purchasables.Add(entry.Item);
            }
        }

        public void Capture(List<SaveData.StockState> states)
        {
            states.Clear();
            foreach (var line in stock)
                states.Add(new SaveData.StockState { itemId = line.Key.Id, count = line.Value });
        }

        /// <summary>저장에 없는 품목(나중에 추가한 것)은 처음 재고 그대로 둔다.</summary>
        public void Restore(List<SaveData.StockState> states)
        {
            foreach (var state in states)
            {
                foreach (var entry in settings.Entries)
                {
                    if (entry.Item == null || entry.Item.Id != state.itemId) continue;
                    stock[entry.Item] = state.count;
                    OnStockChanged?.Invoke(entry.Item, state.count);
                    break;
                }
            }
        }

        /// <summary>재고 개수. 설정에 없는 품목은 0.</summary>
        public int GetCount(ItemData item) =>
            item != null && stock.TryGetValue(item, out int count) ? count : 0;

        /// <summary>1회 구매로 늘어나는 개수. 설정에 없는 품목은 0.</summary>
        public int GetPurchaseUnit(ItemData item) =>
            item != null && purchaseUnits.TryGetValue(item, out int unit) ? unit : 0;

        /// <summary>1회 구매 가격(원). 팔지 않거나 설정에 없는 품목은 0.</summary>
        public int GetPurchasePrice(ItemData item) =>
            item != null && purchasePrices.TryGetValue(item, out int price) ? price : 0;

        /// <summary>구매할 수 있는 품목. 재고 설정에 적힌 순서.</summary>
        public IReadOnlyList<ItemData> Purchasables => purchasables;

        public bool CanConsume(ItemData item, int count = 1) =>
            count > 0 && GetCount(item) >= count;

        /// <summary>재고가 충분하면 count개를 차감하고 true. 부족하면 아무것도 바꾸지 않고 false.</summary>
        public bool TryConsume(ItemData item, int count = 1)
        {
            if (!CanConsume(item, count)) return false;
            int left = stock[item] - count;
            stock[item] = left;
            OnStockChanged?.Invoke(item, left);
            return true;
        }

        /// <summary>꺼냈던 것을 되돌려 count개 늘린다. 설정에 없는 품목이면 false.</summary>
        public bool TryReturn(ItemData item, int count = 1)
        {
            if (count <= 0 || item == null || !stock.ContainsKey(item)) return false;
            int left = stock[item] + count;
            stock[item] = left;
            OnStockChanged?.Invoke(item, left);
            return true;
        }

        /// <summary>재고를 count개로 맞춘다(디버그 패널용). 설정에 없는 품목이거나 음수면 false.</summary>
        public bool TrySet(ItemData item, int count)
        {
            if (count < 0 || item == null || !stock.ContainsKey(item)) return false;
            stock[item] = count;
            OnStockChanged?.Invoke(item, count);
            return true;
        }

        /// <summary>구매 단위 × bulkCount만큼 늘린다. 늘어난 개수를 반환하며, 설정에 없는 품목이면 0.</summary>
        public int Buy(ItemData item, int bulkCount = 1)
        {
            if (bulkCount <= 0) return 0;
            if (item == null || !purchaseUnits.TryGetValue(item, out int unit))
            {
                Debug.LogWarning($"재고 설정에 없는 품목은 구매할 수 없다: {(item != null ? item.name : "null")}", this);
                return 0;
            }
            int added = unit * bulkCount;
            stock[item] += added;
            OnStockChanged?.Invoke(item, stock[item]);
            return added;
        }
    }
}
