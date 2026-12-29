using CinemaRush.Core;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>영업이 끝나면 퇴근하라는 안내를 화면 위에 띄운다.</summary>
    public class ClosingGuideUI : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject root;

        private void OnEnable()
        {
            game.OnStateChanged += HandleState;
            HandleState(game.State);
        }

        private void OnDisable() => game.OnStateChanged -= HandleState;

        private void HandleState(DayState next) => root.SetActive(next == DayState.Closing);
    }
}
