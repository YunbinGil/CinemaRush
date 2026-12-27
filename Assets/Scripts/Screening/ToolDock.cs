using System;
using CinemaRush.Core;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 무전기와 온도계의 거치대. 손에 든 도구를 [C]로 다시 꽂을 수 있고,
    /// 어디에 두었든 다음 날 준비를 시작하면 제자리로 돌아온다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class ToolDock : MonoBehaviour, IInteractable
    {
        [Serializable]
        private struct Slot
        {
            public ItemPickup tool;
            [Tooltip("꽂았을 때의 위치와 방향")]
            public Transform home;
        }

        [SerializeField] private Slot[] slots;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PlayerHands hands;

        private HighlightEffect highlight;

        public string KeyHint => "C";
        public string Description => "거치대에 꽂기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        public bool CanInteract(PlayerHands holder) => FindHeld(holder) >= 0;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.C) return false;
            int index = FindHeld(player.Hands);
            if (index < 0) return false;
            Dock(slots[index]);
            return true;
        }

        private int FindHeld(PlayerHands holder)
        {
            if (!holder.HasMainItem) return -1;
            GameObject held = holder.Inventory.MainSlot.View;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].tool != null && slots[i].tool.gameObject == held) return i;
            return -1;
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            foreach (var slot in slots)
                if (slot.tool != null) Dock(slot);
        }

        private void Dock(Slot slot)
        {
            GameObject view = slot.tool.gameObject;
            var inventory = hands.Inventory;
            if (inventory.MainSlot?.View == view) hands.Place(inventory.MainSlot, slot.home.position);
            else if (inventory.SubSlot?.View == view) hands.Place(inventory.SubSlot, slot.home.position);

            // 던져서 물리가 붙은 도구도 거치대에서는 움직이지 않게 한다.
            if (view.TryGetComponent(out Rigidbody body))
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.isKinematic = true;
            }
            view.transform.SetParent(null, true);
            view.transform.SetPositionAndRotation(slot.home.position, slot.home.rotation);
        }
    }
}
