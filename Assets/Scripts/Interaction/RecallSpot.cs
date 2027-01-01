using System.Collections.Generic;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 거치대가 없는 물건(옥수수 컵)의 제자리. 물건을 다른 곳에 두었을 때만 트리거가 조준되고, [F]로 가져온다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class RecallSpot : MonoBehaviour, IInteractable, IAimTrigger, IHomePreview
    {
        [SerializeField] private ReturnOnNewDay item;

        private HighlightEffect highlight;
        private string itemName;
        private string description = string.Empty;

        public string KeyHint => "F";
        public string Description => description;
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        public bool CanInteract(PlayerHands hands)
        {
            if (item == null || !item.IsAway) return false;
            // 호버 UI가 매 프레임 읽으므로 이름이 바뀔 때만 문자열을 만든다.
            string next = item.ItemName;
            if (next != itemName)
            {
                itemName = next;
                description = $"{next} 제자리로 가져오기";
            }
            return true;
        }

        public void AddHomePoses(List<HomePose> into)
        {
            if (item != null && item.IsAway) into.Add(item.Home);
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.F || item == null || !item.IsAway) return false;
            item.ReturnHome();
            return true;
        }
    }
}
