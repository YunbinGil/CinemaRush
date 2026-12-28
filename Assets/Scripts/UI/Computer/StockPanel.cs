using System.Collections.Generic;
using System.Text;
using CinemaRush.Core;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 재고관리의 '재고 구매' 페이지. 왼쪽에서 묶음 수를 담고 오른쪽에서 합계를 확인해 산다.
    /// 아직 해금하지 않은 메뉴의 품목은 보이지 않는다. 줄은 씬에 두고 여기서는 내용만 바꾼다.
    /// </summary>
    public class StockPanel : MonoBehaviour
    {
        [SerializeField] private StockManager stock;
        [SerializeField] private StockStore store;
        [SerializeField] private StockRow[] rows;

        [Header("안내")]
        [Tooltip("살 수 있는 시간에 보인다")]
        [SerializeField] private GameObject openBanner;
        [Tooltip("영업 중에 보인다")]
        [SerializeField] private GameObject closedBanner;

        [Header("구매 목록")]
        [SerializeField] private GameObject emptyText;
        [SerializeField] private TMP_Text cartNames;
        [SerializeField] private TMP_Text cartAmounts;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text totalText;
        [SerializeField] private TMP_Text afterText;
        [Tooltip("살 수 없는 이유")]
        [SerializeField] private TMP_Text reasonText;
        [SerializeField] private Button buyButton;
        [SerializeField] private Button clearButton;

        [Header("확인 창")]
        [SerializeField] private GameObject confirmPopup;
        [SerializeField] private TMP_Text confirmText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private readonly Dictionary<ItemData, int> cart = new Dictionary<ItemData, int>();
        private readonly List<ItemData> items = new List<ItemData>();
        private readonly StringBuilder names = new StringBuilder();
        private readonly StringBuilder amounts = new StringBuilder();

        private void Awake()
        {
            foreach (var row in rows) row.QuantityChanged += SetQuantity;
            buyButton.onClick.AddListener(AskConfirm);
            clearButton.onClick.AddListener(Clear);
            confirmButton.onClick.AddListener(Buy);
            cancelButton.onClick.AddListener(() => confirmPopup.SetActive(false));
            if (stock.Purchasables.Count > rows.Length)
                Debug.LogWarning("StockPanel: 줄이 부족해 일부를 표시하지 못합니다. 씬에서 줄을 복제해 배열에 추가하세요.", this);
        }

        private void OnEnable()
        {
            confirmPopup.SetActive(false);
            stock.OnStockChanged += HandleStock;
            store.Changed += Refresh;
            if (MenuUnlocks.Instance != null) MenuUnlocks.Instance.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            stock.OnStockChanged -= HandleStock;
            store.Changed -= Refresh;
            if (MenuUnlocks.Instance != null) MenuUnlocks.Instance.Changed -= Refresh;
        }

        private void HandleStock(ItemData item, int count) => Refresh();

        private void SetQuantity(ItemData item, int bundles)
        {
            if (bundles > 0) cart[item] = bundles;
            else cart.Remove(item);
            Refresh();
        }

        private void Clear()
        {
            cart.Clear();
            Refresh();
        }

        private void AskConfirm()
        {
            confirmText.text = $"{store.PriceOf(cart):N0}원어치를 살까요?";
            confirmPopup.SetActive(true);
        }

        private void Buy()
        {
            confirmPopup.SetActive(false);
            // 사는 동안 오는 변경 알림에 담은 것이 남아 보이지 않게 먼저 비운다.
            var order = new Dictionary<ItemData, int>(cart);
            cart.Clear();
            if (!store.TryBuy(order))
                foreach (var line in order) cart[line.Key] = line.Value;
            Refresh();
        }

        private void Refresh()
        {
            bool open = store.IsOpenForPurchase;
            openBanner.SetActive(open);
            closedBanner.SetActive(!open);
            if (!open) confirmPopup.SetActive(false);

            names.Clear();
            amounts.Clear();
            items.Clear();
            foreach (var item in stock.Purchasables)
                if (MenuUnlocks.IsUnlocked(item)) items.Add(item);
            for (int i = 0; i < rows.Length; i++)
            {
                if (i >= items.Count)
                {
                    rows[i].Hide();
                    continue;
                }

                var item = items[i];
                int unit = stock.GetPurchaseUnit(item);
                int price = stock.GetPurchasePrice(item);
                cart.TryGetValue(item, out int bundles);
                rows[i].Show(item, stock.GetCount(item), unit, price, bundles, open);
                if (bundles <= 0) continue;
                names.Append(item.DisplayName).Append(" +").Append(unit * bundles).Append('\n');
                amounts.Append((price * bundles).ToString("N0")).Append("원\n");
            }

            emptyText.SetActive(cart.Count == 0);
            cartNames.text = names.ToString();
            cartAmounts.text = amounts.ToString();

            int total = store.PriceOf(cart);
            bool affordable = total <= store.Balance;
            balanceText.text = $"{store.Balance:N0}원";
            totalText.text = total > 0 ? $"-{total:N0}원" : "0원";
            afterText.text = affordable ? $"{store.Balance - total:N0}원" : "부족";
            reasonText.text = !open ? "영업 중에는 살 수 없어요"
                : !affordable ? $"잔고가 {total - store.Balance:N0}원 모자라요"
                : "";
            buyButton.interactable = open && affordable && total > 0;
            clearButton.interactable = cart.Count > 0;
        }
    }
}
