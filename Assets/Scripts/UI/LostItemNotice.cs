using CinemaRush.Data;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>분실물 주인이 오고 간 것을 무전으로 알린다.</summary>
    public class LostItemNotice : MonoBehaviour
    {
        [SerializeField] private LostItemManager lostItems;
        [SerializeField] private HintPopup popup;
        [SerializeField] private RadioLines lines;

        private void OnEnable() => lostItems.Visited += HandleVisited;

        private void OnDisable() => lostItems.Visited -= HandleVisited;

        private void HandleVisited(ItemData item, OwnerVisit visit)
        {
            string name = item.DisplayName;
            popup.Show("무전", visit switch
            {
                OwnerVisit.Came => lines.OwnerCame(name),
                OwnerVisit.Returned => lines.OwnerReturned(name),
                OwnerVisit.GaveUp => lines.OwnerGaveUp(name),
                OwnerVisit.FoundThrown => lines.OwnerFoundThrown(name),
                _ => lines.OwnerFoundNothing(name),
            });
        }
    }
}
