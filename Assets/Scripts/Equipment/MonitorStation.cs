using CinemaRush.Core;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 주문 모니터. 꺼져 있으면 [좌클릭]으로 켜고, 켜진 모니터에서는 준비 단계에 [F]로 영업을 시작한다.
    /// 주문 목록 표시는 #12에서 붙인다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class MonitorStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private MachineReadyState state;

        private HighlightEffect highlight;

        public string KeyHint => state.IsPoweredOn ? "F" : "좌클릭";
        public string Description => state.IsPoweredOn ? "영업 시작" : "주문 모니터 켜기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private static bool IsPrep => GameManager.Instance != null && GameManager.Instance.State == DayState.Prep;

        public bool CanInteract(PlayerHands hands) => !state.IsWarmingUp && (!state.IsPoweredOn || IsPrep);

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (!CanInteract(player.Hands)) return false;

            if (!state.IsPoweredOn)
            {
                if (key != InteractKey.Click) return false;
                state.Press();
                return true;
            }

            if (key != InteractKey.F) return false;
            GameManager.Instance.StartDay();
            return true;
        }
    }
}
