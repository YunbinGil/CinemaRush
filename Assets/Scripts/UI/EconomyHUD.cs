using CinemaRush.Core;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>잔고와 평판 표시. 값이 바뀔 때만 갱신한다.</summary>
    public class EconomyHUD : MonoBehaviour
    {
        [SerializeField] private EconomyManager economy;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text starsText;

        private void OnEnable()
        {
            economy.Changed += ShowBalance;
            reputation.Changed += ShowStars;
        }

        private void OnDisable()
        {
            economy.Changed -= ShowBalance;
            reputation.Changed -= ShowStars;
        }

        // 매니저의 Awake가 시작값을 채운 뒤에 처음 그린다.
        private void Start()
        {
            ShowBalance();
            ShowStars();
        }

        private void ShowBalance() => balanceText.text = $"잔고 {economy.Balance:N0}원";

        private void ShowStars() => starsText.text = $"평판 {reputation.Stars:0.00}";
    }
}
