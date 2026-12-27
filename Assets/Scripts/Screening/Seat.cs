using System.Collections.Generic;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 좌석 하나. +Z가 스크린 쪽이다. 퇴장 뒤 남은 것(<see cref="SeatMess"/>, 시트)을 들고 있고, 더럽히고 치우는 것은
    /// <see cref="CleaningManager"/>가 한다. 좌석 충돌체가 위에 놓인 시트를 덮으므로 시트 줍기는 좌석이 대신 받는다.
    /// </summary>
    public class Seat : MonoBehaviour, IInteractable
    {
        private readonly List<SeatMess> messes = new List<SeatMess>();
        private ItemPickup sheet;

        /// <summary>치울 것이 남아 손님이 앉으면 불평하는지.</summary>
        public bool IsDirty => messes.Count > 0 || HasSheet;
        public bool HasSheet => sheet != null;

        public string KeyHint => HasSheet ? sheet.KeyHint : string.Empty;
        public string Description => HasSheet ? sheet.Description : string.Empty;
        public HighlightEffect Highlight => HasSheet ? sheet.Highlight : null;

        public bool Has(SeatEventKind kind) =>
            kind == SeatEventKind.Sheet ? HasSheet : messes.Exists(mess => mess.Kind == kind);

        public void Add(SeatMess mess) => messes.Add(mess);

        public void Remove(SeatMess mess) => messes.Remove(mess);

        public void Put(ItemPickup next) => sheet = next;

        /// <summary>바닥에 남은 것을 모두 한 번에 치운다. 시트는 보관함에 꽂아야 하므로 그대로 둔다.</summary>
        public void Clean()
        {
            for (int i = messes.Count - 1; i >= 0; i--) messes[i].Finish();
        }

        public bool CanInteract(PlayerHands hands) => HasSheet && sheet.CanInteract(hands);

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (!HasSheet || !sheet.Interact(player, key)) return false;
            // 손이 가득 차 못 주웠으면 부모가 없는 채로 좌석에 남는다.
            if (sheet.transform.parent != null)
            {
                sheet.Highlight.ClearHover();
                sheet = null;
            }
            return true;
        }
    }
}
