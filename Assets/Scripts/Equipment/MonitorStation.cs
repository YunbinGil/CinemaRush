using CinemaRush.Core;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 주문 모니터. 꺼져 있으면 [좌클릭]으로 켜고, 켜진 모니터에서는 준비 단계에 [F]로 영업을 시작한다.
    /// 영업 중에는 [좌클릭]으로 화면의 버튼을 바로 누르고,
    /// 버튼이 아닌 곳을 누르면 주문 화면을 크게 본다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class MonitorStation : MonoBehaviour, IInteractable, IFingerTouch
    {
        [SerializeField] private MachineReadyState state;
        [SerializeField] private ScreenTouch touch;
        [Tooltip("다른 필수 머신이 꺼져 있으면 영업 시작 안내에 알린다")]
        [SerializeField] private PrepChecklist prepChecklist;

        private HighlightEffect highlight;

        public string KeyHint => state.IsPoweredOn && IsPrep ? "F" : "좌클릭";
        public string Description => !state.IsPoweredOn ? "주문 모니터 켜기" : IsPrep ? StartDescription
            : touch.IsAimingButton ? "터치" : "주문 보기";
        private string StartDescription => prepChecklist == null || prepChecklist.CanOpen ? "영업 시작"
            : prepChecklist.NeedsClockIn ? "영업 시작 (출근 먼저)" : "영업 시작 (아직 안 켠 머신이 있어요)";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private static bool IsPrep => GameManager.Instance != null && GameManager.Instance.State == DayState.Prep;

        private static bool IsOpen => GameManager.Instance != null && GameManager.Instance.State == DayState.Open;

        public bool CanInteract(PlayerHands hands) => !state.IsWarmingUp && (!state.IsPoweredOn || IsPrep || IsOpen);

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (!CanInteract(player.Hands)) return false;

            if (!state.IsPoweredOn)
            {
                if (key != InteractKey.Click) return false;
                state.Press();
                return true;
            }

            if (IsOpen)
            {
                if (key != InteractKey.Click) return false;
                touch.BeginPress();
                return true;
            }

            if (key != InteractKey.F) return false;
            GameManager.Instance.StartDay();
            return true;
        }
    }
}
