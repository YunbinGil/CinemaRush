using System.Collections.Generic;
using System.Text;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Orders;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 주문관리의 '품절 차단' 페이지. 왼쪽은 메뉴에 들어가는 품목(품절이 위), 오른쪽은 지금 주문에 나오는 메뉴다.
    /// 품목과 메뉴는 BalanceTable의 주문 후보 중 해금한 것에서 모은다. 줄은 씬에 두고 여기서는 내용만 바꾼다.
    /// </summary>
    public class SoldOutPanel : MonoBehaviour
    {
        [SerializeField] private BalanceTable balance;
        [SerializeField] private StockManager stock;
        [SerializeField] private SalesBlock salesBlock;
        [SerializeField] private SoldOutRow[] itemRows;
        [SerializeField] private MenuStatusRow[] menuRows;
        [Tooltip("품절인 품목이 있을 때 보인다")]
        [SerializeField] private GameObject alertBanner;
        [SerializeField] private TMP_Text alertText;
        [Tooltip("모든 품목에 재고가 있을 때 보인다")]
        [SerializeField] private GameObject okBanner;

        private readonly List<MenuItemData> singles = new List<MenuItemData>();
        private readonly List<ComboData> combos = new List<ComboData>();
        private readonly List<ItemData> items = new List<ItemData>();
        private readonly List<string> usedBy = new List<string>();

        private void Awake()
        {
            foreach (var row in itemRows) row.BlockRequested += salesBlock.SetBlocked;
        }

        private void Rebuild()
        {
            Collect();
            if (items.Count > itemRows.Length || singles.Count + combos.Count > menuRows.Length)
                Debug.LogWarning("SoldOutPanel: 줄이 부족해 일부를 표시하지 못합니다. 씬에서 줄을 복제해 배열에 추가하세요.", this);
            Refresh();
        }

        private void OnEnable()
        {
            stock.OnStockChanged += HandleStock;
            salesBlock.Changed += Refresh;
            if (MenuUnlocks.Instance != null) MenuUnlocks.Instance.Changed += Rebuild;
            Rebuild();
        }

        private void OnDisable()
        {
            stock.OnStockChanged -= HandleStock;
            salesBlock.Changed -= Refresh;
            if (MenuUnlocks.Instance != null) MenuUnlocks.Instance.Changed -= Rebuild;
        }

        private void HandleStock(ItemData item, int count) => Refresh();

        private void Collect()
        {
            singles.Clear();
            combos.Clear();
            items.Clear();
            usedBy.Clear();
            foreach (var candidate in balance.Candidates)
            {
                if (candidate.weight <= 0f) continue;
                if (candidate.combo != null)
                {
                    if (MenuUnlocks.IsUnlocked(candidate.combo)) combos.Add(candidate.combo);
                }
                else if (candidate.item != null && MenuUnlocks.IsUnlocked(candidate.item)) singles.Add(candidate.item);
            }

            foreach (var menu in singles) AddItems(menu);
            foreach (var combo in combos)
                foreach (var part in combo.Parts) AddItems(part.item);
            foreach (var item in items) usedBy.Add(Describe(item));
        }

        private void AddItems(MenuItemData menu)
        {
            if (menu.StockItems == null) return;
            foreach (var item in menu.StockItems)
                if (!items.Contains(item)) items.Add(item);
        }

        // 그 품목이 들어가는 메뉴. 콤보는 이름이 길어 개수만 적는다.
        private string Describe(ItemData item)
        {
            var text = new StringBuilder();
            foreach (var menu in singles)
                if (Uses(menu, item)) text.Append(text.Length > 0 ? ", " : "").Append(menu.DisplayName);

            int comboCount = 0;
            foreach (var combo in combos)
            {
                foreach (var part in combo.Parts)
                {
                    if (!Uses(part.item, item)) continue;
                    comboCount++;
                    break;
                }
            }
            if (comboCount > 0) text.Append(text.Length > 0 ? ", " : "").Append($"콤보 {comboCount}종");
            return text.ToString();
        }

        private static bool Uses(MenuItemData menu, ItemData item) =>
            menu.StockItems != null && System.Array.IndexOf(menu.StockItems, item) >= 0;

        private void Refresh()
        {
            int row = 0, soldOut = 0, blocked = 0;
            // 품절을 먼저, 나머지는 그 뒤에 같은 순서로.
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    int count = stock.GetCount(items[i]);
                    bool empty = count <= 0;
                    if (empty != (pass == 0)) continue;
                    bool isBlocked = salesBlock.IsBlocked(items[i]);
                    if (empty) soldOut++;
                    if (isBlocked) blocked++;
                    if (row < itemRows.Length) itemRows[row++].Show(items[i], usedBy[i], count, isBlocked);
                }
            }
            for (; row < itemRows.Length; row++) itemRows[row].Hide();

            int stopped = ShowMenus();
            alertBanner.SetActive(soldOut > 0);
            okBanner.SetActive(soldOut == 0);
            if (soldOut > 0) alertText.text = $"품절 {soldOut}개 · 차단 중 {blocked}개 · 주문이 멈춘 메뉴 {stopped}개";
        }

        // 메뉴 줄을 채우고 주문이 멈춘 메뉴 수를 돌려준다.
        private int ShowMenus()
        {
            int row = 0, stopped = 0;
            foreach (var menu in singles)
                stopped += ShowMenu(ref row, menu.DisplayName, salesBlock.BlockerOf(menu));
            foreach (var combo in combos)
                stopped += ShowMenu(ref row, combo.DisplayName, salesBlock.BlockerOf(combo));
            for (; row < menuRows.Length; row++) menuRows[row].Hide();
            return stopped;
        }

        private int ShowMenu(ref int row, string menu, ItemData blocker)
        {
            if (row < menuRows.Length) menuRows[row++].Show(menu, blocker);
            return blocker != null ? 1 : 0;
        }
    }
}
