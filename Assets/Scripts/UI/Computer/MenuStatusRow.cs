using CinemaRush.Data;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>품절 차단 페이지의 메뉴 한 줄. 지금 새 주문에 나오는지 보여 준다.</summary>
    public class MenuStatusRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private GameObject onSale;
        [SerializeField] private TMP_Text stoppedText;

        /// <param name="blocker">이 메뉴를 멈춘 품목. 팔고 있으면 null.</param>
        public void Show(string menu, ItemData blocker)
        {
            gameObject.SetActive(true);
            nameText.text = menu;
            onSale.SetActive(blocker == null);
            stoppedText.gameObject.SetActive(blocker != null);
            if (blocker != null) stoppedText.text = $"중지 · {blocker.DisplayName}";
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
