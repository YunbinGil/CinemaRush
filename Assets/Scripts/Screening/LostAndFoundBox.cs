using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>매점의 분실물 보관함. 손에 든 분실물을 [C]로 넣는다. 주인이 찾아오는 것(#111)은 <see cref="Items"/>를 쓴다.</summary>
    [RequireComponent(typeof(HighlightEffect))]
    public class LostAndFoundBox : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private CleaningManager cleaning;
        [Tooltip("넣은 물건이 놓이는 자리. 다 차면 처음 자리부터 겹쳐 놓는다")]
        [SerializeField] private Transform[] places;

        private readonly List<ItemInstance> items = new List<ItemInstance>();
        private HighlightEffect highlight;

        /// <summary>오늘 넣은 분실물.</summary>
        public IReadOnlyList<ItemInstance> Items => items;

        public string KeyHint => "C";
        public string Description => "분실물 보관함에 넣기";
        public HighlightEffect Highlight => highlight != null ? highlight : (highlight = GetComponent<HighlightEffect>());

        private void OnEnable() => gameManager.OnStateChanged += HandleState;

        private void OnDisable() => gameManager.OnStateChanged -= HandleState;

        public bool CanInteract(PlayerHands hands) =>
            hands.HasMainItem && hands.Inventory.MainSlot.Data.Kind == ItemKind.LostItem;

        public bool Interact(PlayerInteractor player, InteractKey key)
        {
            if (key != InteractKey.C || !CanInteract(player.Hands)) return false;

            var item = player.Hands.Inventory.MainSlot;
            var place = places[items.Count % places.Length];
            player.Hands.Place(item, place.position);
            // 넣은 뒤에는 상자만 조준되도록 물건의 충돌을 끈다. 던졌던 물건은 물리도 멈춘다.
            foreach (var part in item.View.GetComponentsInChildren<Collider>()) part.enabled = false;
            if (item.View.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            item.View.transform.SetPositionAndRotation(place.position, place.rotation);

            items.Add(item);
            cleaning.StoreLostItem(item.View);
            return true;
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            foreach (var item in items)
                if (item.View != null) Destroy(item.View);
            items.Clear();
        }
    }
}
