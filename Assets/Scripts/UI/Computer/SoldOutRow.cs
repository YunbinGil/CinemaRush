using System;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>품절 차단 페이지의 품목 한 줄. 모양은 씬에 두고 여기서는 내용과 표시 여부만 바꾼다.</summary>
    public class SoldOutRow : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [Tooltip("품목에 그림이 없을 때 대신 보인다")]
        [SerializeField] private GameObject unknownIcon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text usedByText;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private GameObject soldOutText;
        [Tooltip("품절이고 아직 막지 않았을 때 보인다")]
        [SerializeField] private Button blockButton;
        [Tooltip("막은 상태에서 보인다. 누르면 푼다")]
        [SerializeField] private Button blockedButton;
        [Tooltip("재고가 있어 막을 수 없을 때 보인다")]
        [SerializeField] private GameObject notAvailable;

        private ItemData item;

        /// <summary>품목을 막아 달라(true)거나 풀어 달라(false)고 했을 때.</summary>
        public event Action<ItemData, bool> BlockRequested;

        private void Awake()
        {
            blockButton.onClick.AddListener(() => BlockRequested?.Invoke(item, true));
            blockedButton.onClick.AddListener(() => BlockRequested?.Invoke(item, false));
        }

        public void Show(ItemData shown, string usedBy, int count, bool blocked)
        {
            item = shown;
            gameObject.SetActive(true);
            icon.enabled = shown.Icon != null;
            icon.sprite = shown.Icon;
            unknownIcon.SetActive(shown.Icon == null);
            nameText.text = shown.DisplayName;
            usedByText.text = usedBy;

            bool soldOut = count <= 0;
            countText.gameObject.SetActive(!soldOut);
            if (!soldOut) countText.text = $"재고 {count}";
            soldOutText.SetActive(soldOut);
            blockButton.gameObject.SetActive(soldOut && !blocked);
            blockedButton.gameObject.SetActive(blocked);
            notAvailable.SetActive(!soldOut && !blocked);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
