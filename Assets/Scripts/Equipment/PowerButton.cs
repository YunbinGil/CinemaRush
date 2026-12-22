using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>머신의 전원 버튼([좌클릭]). 켜져 있거나 예열 중이면 반응하지 않는다.</summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class PowerButton : MonoBehaviour, IInteractable
    {
        [SerializeField] private MachineReadyState state;
        [SerializeField] private string description = "전원 켜기";

        private HighlightEffect highlight;

        public string KeyHint => "좌클릭";
        public string Description => description;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        public bool CanInteract(PlayerHands hands) => !state.IsPoweredOn && !state.IsWarmingUp;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.Click || !CanInteract(player.Hands)) return false;
            state.Press();
            return true;
        }
    }
}
