using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 분실물 보관함의 안쪽. 손에 든 분실물을 [F]로 넣고, 넣은 물건은 직접 조준해 [E]로 꺼낸다.
    /// 상자를 당기고 넣는 것은 <see cref="Kitchen.DrawerBox"/>가 맡고, 물건은 상자를 따라 움직인다.
    /// </summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class LostAndFoundBox : MonoBehaviour, IInteractable
    {
        [SerializeField] private LostItemManager lostItems;
        [SerializeField] private PlayerHands playerHands;
        [Tooltip("넣은 물건이 놓이는 자리. 다 차면 처음 자리에 겹쳐 놓는다")]
        [SerializeField] private Transform[] places;

        private HighlightEffect highlight;

        public string KeyHint => "F";
        public string Description => "분실물 넣기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        public bool CanInteract(PlayerHands hands) =>
            hands.HasMainItem && hands.Inventory.MainSlot.Data.Kind == ItemKind.LostItem;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            // [C]도 받는다. 받지 않으면 상자 안에 내려놓기만 하고 보관은 되지 않는다.
            if (key != InteractKey.F && key != InteractKey.C || !CanInteract(player.Hands)) return false;
            Put(player.Hands.Inventory.MainSlot);
            return true;
        }

        /// <summary>물건을 빈자리에 놓고 보관한 것으로 알린다. 손에 든 것이면 손에서 뺀다.</summary>
        public void Put(ItemInstance item)
        {
            var place = FreePlace();
            playerHands.Place(item, place.position);
            // 던졌던 물건은 물리도 멈춘다. 다시 집으면 자리에서 저절로 빠진다.
            if (item.View.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            item.View.transform.SetParent(place, true);
            item.View.transform.SetPositionAndRotation(place.position, place.rotation);
            lostItems.Store(item);
        }

        private Transform FreePlace()
        {
            foreach (var place in places)
                if (place.childCount == 0) return place;
            return places[0];
        }
    }
}
