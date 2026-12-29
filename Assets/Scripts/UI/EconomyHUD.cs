using CinemaRush.Core;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>잔고 표시. 값이 바뀔 때만 갱신한다. 평판은 <see cref="ReputationStarsUI"/>가 별로 보여 준다.</summary>
    public class EconomyHUD : MonoBehaviour
    {
        [SerializeField] private EconomyManager economy;
        [SerializeField] private TMP_Text balanceText;

        private void OnEnable() => economy.Changed += ShowBalance;

        private void OnDisable() => economy.Changed -= ShowBalance;

        // 매니저의 Awake가 시작값을 채운 뒤에 처음 그린다.
        private void Start() => ShowBalance();

        private void ShowBalance() => balanceText.text = $"잔고 {economy.Balance:N0}원";
    }
}
