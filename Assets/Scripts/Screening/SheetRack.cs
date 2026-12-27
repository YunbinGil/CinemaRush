using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>복도의 시트 보관함. 손에 든 시트를 [C]로 꽂으면 빈칸이 하나씩 찬다. 다음 날에는 처음 상태로 돌아간다.</summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class SheetRack : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private CleaningManager cleaning;
        [Tooltip("시트를 꽂으면 켜지는 모형. 순서대로 찬다")]
        [SerializeField] private GameObject[] emptySlots;

        private HighlightEffect highlight;
        private int filled;

        public string KeyHint => "C";
        public string Description => "시트 꽂기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void Awake() => ShowFilled(0);

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        public bool CanInteract(PlayerHands hands) =>
            hands.HasMainItem && hands.Inventory.MainSlot.Data.Kind == ItemKind.Sheet;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.C || !CanInteract(player.Hands)) return false;

            cleaning.ReturnSheet(player.Hands.Inventory.MainSlot.View);
            player.Hands.ConsumeMain();
            ShowFilled(filled + 1);
            return true;
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Prep) ShowFilled(0);
        }

        private void ShowFilled(int count)
        {
            filled = Mathf.Min(count, emptySlots.Length);
            for (int i = 0; i < emptySlots.Length; i++) emptySlots[i].SetActive(i < filled);
        }
    }
}
