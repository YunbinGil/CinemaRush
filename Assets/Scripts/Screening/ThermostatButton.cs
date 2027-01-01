using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>온도조절기의 ▲ 또는 ▼ 버튼. [좌클릭]하면 설정 온도를 한 칸 바꾼다.</summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class ThermostatButton : MonoBehaviour, IInteractable
    {
        [SerializeField] private Thermostat thermostat;
        [Tooltip("누를 때 더하는 온도(℃)")]
        [SerializeField] private int step = 1;
        [SerializeField] private string description = "1관 온도 올리기";

        private HighlightEffect highlight;

        public string KeyHint => "좌클릭";
        public string Description => description;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        public bool CanInteract(PlayerHands hands) => thermostat.CanAdjust;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.Click) return false;
            thermostat.Adjust(step);
            return true;
        }
    }
}
