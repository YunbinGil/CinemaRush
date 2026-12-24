using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 관리 컴퓨터. 꺼져 있으면 [좌클릭]으로 켜고, 켜져 있으면 [좌클릭]으로 화면을 크게 본다.
    /// 주문 모니터와 달리 확대하지 않고 바로 만지는 조작은 없다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class ComputerStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private MachineReadyState state;
        [SerializeField] private MonitorZoomView zoomView;

        private HighlightEffect highlight;

        public string KeyHint => "좌클릭";
        public string Description => state.IsPoweredOn ? "컴퓨터 보기" : "관리 컴퓨터 켜기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        public bool CanInteract(PlayerHands hands) => !state.IsWarmingUp;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.Click || !CanInteract(player.Hands)) return false;

            if (state.IsPoweredOn) zoomView.Open();
            else state.Press();
            return true;
        }
    }
}
