using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 상호작용 시스템 확인용 더미 대상. 실제 설비·픽업존이 생기면 씬에서 제거한다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class DebugInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string keyHint = "E";
        [SerializeField] private string description = "Debug Interact";
        [Tooltip("false면 상호작용 불가 대상처럼 강조·힌트가 뜨지 않아야 한다")]
        [SerializeField] private bool interactable = true;

        private HighlightEffect highlight;

        public string KeyHint => keyHint;
        public string Description => description;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        public bool CanInteract(PlayerHands hands) => interactable;

        public void Interact(PlayerInteractor player)
        {
            Debug.Log($"[DebugInteractable] {name} interacted", this);
        }
    }
}
