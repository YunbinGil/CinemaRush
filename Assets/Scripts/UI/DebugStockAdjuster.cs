using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 디버그 패널의 「재고 조정」 하위 패널. <see cref="DebugPanel"/>과 같은 오브젝트에 두고, 하위 패널은 DebugPanel이 여닫는다.
    /// 품목 버튼(<see cref="DebugStockButton"/>)을 누르면 팝업을 열어 재고를 0으로 비우거나 10개 늘리거나, 입력한 숫자로 바꾼다.
    /// </summary>
    public class DebugStockAdjuster : MonoBehaviour
    {
        private const int AddStep = 10;

        [Tooltip("품목 버튼이 들어가는 스크롤 뷰의 Content")]
        [SerializeField] private RectTransform content;
        [Tooltip("새 품목 버튼을 만들 때 베끼는 원본. 꺼 둔다")]
        [SerializeField] private DebugStockButton buttonTemplate;

        [Header("팝업")]
        [SerializeField] private GameObject popup;
        [SerializeField] private TMP_Text popupLabel;
        [SerializeField] private Button zeroButton;
        [SerializeField] private Button addButton;
        [Tooltip("숫자를 넣고 Enter를 누르면 그 개수로 바꾼다")]
        [SerializeField] private TMP_InputField input;
        [SerializeField] private Button closeButton;

        private readonly Dictionary<ItemData, DebugStockButton> buttons = new();
        private StockManager stock;
        private ItemData selected;

        public RectTransform Content => content;
        public DebugStockButton ButtonTemplate => buttonTemplate;

        // StockManager는 Awake에서 재고를 채우므로 Start에서 읽는다.
        private void Start()
        {
            if (!Debug.isDebugBuild) return;

            stock = StockManager.Instance;
            if (stock == null) return;

            foreach (var entry in content.GetComponentsInChildren<DebugStockButton>(true))
            {
                var item = entry.Item;
                if (item == null) continue;
                entry.Button.onClick.AddListener(() => Open(item));
                entry.Show(stock.GetCount(item));
                buttons[item] = entry;
            }
            zeroButton.onClick.AddListener(() => stock.TrySet(selected, 0));
            addButton.onClick.AddListener(() => stock.TryReturn(selected, AddStep));
            closeButton.onClick.AddListener(ClosePopup);
            input.onValidateInput = (_, _, c) => char.IsDigit(c) ? c : '\0';
            input.onSubmit.AddListener(text =>
            {
                if (int.TryParse(text, out int count)) stock.TrySet(selected, count);
                input.SetTextWithoutNotify("");
            });
            stock.OnStockChanged += OnStockChanged;
        }

        private void OnDestroy()
        {
            if (stock != null) stock.OnStockChanged -= OnStockChanged;
        }

        public void ClosePopup()
        {
            if (popup != null) popup.SetActive(false);
        }

        private void Open(ItemData item)
        {
            selected = item;
            input.SetTextWithoutNotify("");
            ShowSelected(stock.GetCount(item));
            popup.SetActive(true);
        }

        private void OnStockChanged(ItemData item, int count)
        {
            if (buttons.TryGetValue(item, out var button)) button.Show(count);
            if (item == selected) ShowSelected(count);
        }

        private void ShowSelected(int count) => popupLabel.text = $"{selected.DisplayName}  {count}";
    }
}
