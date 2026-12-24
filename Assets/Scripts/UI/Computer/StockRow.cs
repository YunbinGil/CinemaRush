using System;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>재고 구매 페이지의 품목 한 줄. 모양은 씬에 두고 여기서는 내용과 표시 여부만 바꾼다.</summary>
    public class StockRow : MonoBehaviour
    {
        private const int MaxBundles = 99;

        [SerializeField] private Image icon;
        [Tooltip("품목에 그림이 없을 때 대신 보인다")]
        [SerializeField] private GameObject unknownIcon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private GameObject soldOutText;
        [SerializeField] private TMP_Text bundleText;
        [SerializeField] private Button minusButton;
        [SerializeField] private Button plusButton;
        [SerializeField] private TMP_InputField quantityField;
        [SerializeField] private TMP_Text amountText;
        [Tooltip("하나라도 담았을 때 보인다")]
        [SerializeField] private GameObject selectedMark;

        private ItemData item;
        private int price;
        private int quantity;

        /// <summary>품목의 묶음 수를 바꿨을 때.</summary>
        public event Action<ItemData, int> QuantityChanged;

        private void Awake()
        {
            minusButton.onClick.AddListener(() => Change(quantity - 1));
            plusButton.onClick.AddListener(() => Change(quantity + 1));
            quantityField.onValueChanged.AddListener(text => Change(int.TryParse(text, out int typed) ? typed : 0));
            // 입력을 마치면 빈칸이나 앞의 0을 정리한다.
            quantityField.onEndEdit.AddListener(_ => quantityField.SetTextWithoutNotify(quantity.ToString()));
        }

        public void Show(ItemData shown, int count, int unit, int unitPrice, int bundles, bool canEdit)
        {
            item = shown;
            price = unitPrice;
            quantity = bundles;
            gameObject.SetActive(true);
            icon.enabled = shown.Icon != null;
            icon.sprite = shown.Icon;
            unknownIcon.SetActive(shown.Icon == null);
            nameText.text = shown.DisplayName;

            countText.gameObject.SetActive(count > 0);
            if (count > 0) countText.text = count.ToString();
            soldOutText.SetActive(count <= 0);
            bundleText.text = $"{unit}개 · {unitPrice:N0}원";
            amountText.text = bundles > 0 ? $"{(long)unitPrice * bundles:N0}원" : "–";
            selectedMark.SetActive(bundles > 0);

            minusButton.interactable = canEdit && bundles > 0;
            plusButton.interactable = canEdit && bundles < MaxBundles;
            quantityField.interactable = canEdit;
            // 입력 중인 칸은 덮어쓰지 않는다.
            if (!quantityField.isFocused) quantityField.SetTextWithoutNotify(bundles.ToString());
        }

        public void Hide() => gameObject.SetActive(false);

        private void Change(int next)
        {
            int clamped = Mathf.Clamp(next, 0, MaxBundles);
            if (clamped != next) quantityField.SetTextWithoutNotify(clamped.ToString());
            if (clamped != quantity) QuantityChanged?.Invoke(item, clamped);
        }
    }
}
