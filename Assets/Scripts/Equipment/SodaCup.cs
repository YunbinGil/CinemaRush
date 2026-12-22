using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 소다 컵. 뚜껑을 든 채 이 컵을 바라보거나, 이 컵을 든 채 뚜껑을 바라보고 [F]를 누르면 뚜껑이 덮여 완성 소다가 된다.
    /// </summary>
    [RequireComponent(typeof(ItemPickup))]
    public class SodaCup : MonoBehaviour, ICombinable
    {
        [Tooltip("덮였을 때만 켜지는 뚜껑(빨대 포함) 모양")]
        [SerializeField] private GameObject lidVisual;
        [Tooltip("뚜껑을 덮은 뒤의 품목")]
        [SerializeField] private ItemData sodaItem;

        public bool HasLid => lidVisual.activeSelf;
        public ItemData SodaItem => sodaItem;
        public string CombineDescription => "뚜껑 덮기";

        public bool CanCombine(PlayerHands hands)
        {
            ItemInstance main = hands.Inventory.MainSlot;
            return !HasLid && main != null && main.View.TryGetComponent(out SodaLid _);
        }

        public void Combine(PlayerHands hands)
        {
            hands.ConsumeMain();
            AttachLid();
        }

        public void AttachLid()
        {
            lidVisual.SetActive(true);
            GetComponent<ItemPickup>().SetItem(sodaItem);
        }
    }
}
