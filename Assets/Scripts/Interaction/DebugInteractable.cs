using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 상호작용 시스템 확인용 더미 대상. 지정한 키 하나에만 반응하며 콘솔에 로그를 남긴다.
    /// 실제 설비·픽업존이 생기면 씬에서 제거한다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class DebugInteractable : MonoBehaviour, IInteractable
    {
        [Tooltip("이 대상이 반응하는 조작 키. 호버 UI에도 이 키가 표시된다")]
        [SerializeField] private InteractKey acceptedKey = InteractKey.E;
        [SerializeField] private string description = "Debug Interact";
        [Tooltip("false면 상호작용 불가 대상처럼 강조·힌트가 뜨지 않아야 한다")]
        [SerializeField] private bool interactable = true;

        private HighlightEffect highlight;

        public string KeyHint => acceptedKey.ToString();
        public string Description => description;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        public bool CanInteract(PlayerHands hands) => interactable;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != acceptedKey) return false;
            Debug.Log($"[DebugInteractable] {name}: [{key}] 처리됨", this);
            return true;
        }
    }
}
