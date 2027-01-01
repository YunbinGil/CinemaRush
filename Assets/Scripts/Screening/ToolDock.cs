using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 무전기와 온도계의 거치대. 손에 든 도구를 [C]로 다시 꽂을 수 있고, 다른 곳에 둔 도구는 [F]로 가져온다.
    /// 어디에 두었든 다음 날 준비를 시작하면 제자리로 돌아온다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class ToolDock : MonoBehaviour, IInteractable, IHomePreview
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

        private bool fetching;   // 지금 안내하는 조작이 [F] 가져오기인지
        private int describedAway;   // 가져오기 문구를 만든 때의 빠진 칸(비트)
        private string fetchDescription;

        public string KeyHint => fetching ? "F" : "C";
        public string Description => fetching ? fetchDescription : "거치대에 꽂기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        public bool CanInteract(PlayerHands holder)
        {
            bool canDock = FindHeld(holder) >= 0;
            int away = canDock ? 0 : AwayMask();
            fetching = away != 0;
            if (fetching && away != describedAway) Describe(away);
            return canDock || fetching;
        }

        public void AddHomePoses(List<HomePose> into)
        {
            if (!fetching) return;
            foreach (var slot in slots)
                if (IsAway(slot)) into.Add(new HomePose(slot.tool.transform, slot.home.position, slot.home.rotation));
        }

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key == InteractKey.F) return FetchAway();
            if (key != InteractKey.C) return false;
            int index = FindHeld(player.Hands);
            if (index < 0) return false;
            Dock(slots[index]);
            return true;
        }

        private bool IsAway(Slot slot) => slot.tool != null && hands.IsAway(slot.tool.gameObject, slot.home.position);

        private int AwayMask()
        {
            int mask = 0;
            for (int i = 0; i < slots.Length; i++)
                if (IsAway(slots[i])) mask |= 1 << i;
            return mask;
        }

        // 호버 UI가 매 프레임 읽으므로 빠진 칸이 바뀔 때만 문자열을 만든다.
        private void Describe(int away)
        {
            describedAway = away;
            var names = new List<string>();
            for (int i = 0; i < slots.Length; i++)
                if ((away & (1 << i)) != 0) names.Add(slots[i].tool.Item.DisplayName);
            fetchDescription = $"{string.Join(", ", names)} 제자리로 가져오기";
        }

        private bool FetchAway()
        {
            bool any = false;
            foreach (var slot in slots)
            {
                if (!IsAway(slot)) continue;
                Dock(slot);
                any = true;
            }
            return any;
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

        private void Dock(Slot slot) => hands.ReturnTo(slot.tool.gameObject, slot.home.position, slot.home.rotation);
    }
}
