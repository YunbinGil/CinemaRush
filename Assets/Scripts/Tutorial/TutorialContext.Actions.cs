using System.Collections.Generic;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>
    /// 디버그의 "다음 단계"가 플레이어 대신 할 일을 할 때 쓰는 조작. 각 조건의 <see cref="StepCondition.Complete"/>가 부른다.
    /// </summary>
    public partial class TutorialContext
    {
        public ReceiptPrinter Printer;
        /// <summary>제자리를 모르는 물건을 내려놓을 곳(지금 단계가 강조한 대상 위).</summary>
        public Vector3? DropPoint;

        // 씬에 처음부터 놓여 있던 물건(옥수수 컵 등)의 제자리.
        private readonly Dictionary<GameObject, (Transform parent, Vector3 position, Quaternion rotation)> homes =
            new Dictionary<GameObject, (Transform, Vector3, Quaternion)>();

        public void RememberHomes()
        {
            homes.Clear();
            foreach (var pickup in Object.FindObjectsByType<ItemPickup>())
            {
                Transform view = pickup.transform;
                homes[pickup.gameObject] = (view.parent, view.position, view.rotation);
            }
        }

        /// <summary><paramref name="item"/>을 메인 손에 들게 한다. 월드에 있으면 그것을, 없으면 새로 만든다.</summary>
        public ItemInstance Give(ItemData item)
        {
            var main = Hands.Inventory.MainSlot;
            if (main != null && main.Data == item) return main;
            if (Hands.Inventory.SubSlot != null && Hands.Inventory.SubSlot.Data == item)
            {
                Hands.Swap();
                return Hands.Inventory.MainSlot;
            }
            ItemPickup found = FindLoose(item);
            return Hold(item, found != null ? found.gameObject : Spawn(item));
        }

        /// <summary>새로 만들어 메인 손에 들린다.</summary>
        public ItemInstance GiveNew(ItemData item) => Hold(item, Spawn(item));

        private ItemInstance Hold(ItemData item, GameObject view)
        {
            if (view.TryGetComponent(out Receipt _)) Printer.FinishPrinting();
            FreeMainHand();
            var instance = new ItemInstance(item, view);
            view.SetActive(true);
            Hands.TryPickUp(instance);
            return instance;
        }

        private void FreeMainHand()
        {
            if (!Hands.HasMainItem) return;
            if (Hands.Inventory.SubSlot == null) Hands.Swap();
            else PutDownMain();
        }

        /// <summary>메인 손의 물건을 제자리(없으면 강조한 대상 위)에 내려놓는다.</summary>
        public void PutDownMain()
        {
            var main = Hands.Inventory.MainSlot;
            if (main == null) return;

            if (homes.TryGetValue(main.View, out var home))
            {
                Hands.Place(main, home.position);
                main.View.transform.SetParent(home.parent, true);
                main.View.transform.SetPositionAndRotation(home.position, home.rotation);
                return;
            }
            Transform player = Hands.transform;
            Hands.Place(main, DropPoint ?? player.position + player.forward * 0.6f + Vector3.up);
        }

        private static GameObject Spawn(ItemData item)
        {
            var view = Object.Instantiate(item.Prefab);
            var pickup = view.GetComponent<ItemPickup>();
            if (pickup.Item == item) return view;

            // 완성품은 빈 용기 프리팹을 채워 만든다.
            if (view.TryGetComponent(out SodaCup cup) && cup.SodaItem == item) cup.AttachLid();
            else if (view.TryGetComponent(out PopcornBucket bucket)) bucket.AddFill(1f);
            if (pickup.Item != item) pickup.SetItem(item);
            return view;
        }

        // 트레이나 설비에 담기지 않고 손에도 없는 물건.
        private ItemPickup FindLoose(ItemData item)
        {
            foreach (var pickup in Object.FindObjectsByType<ItemPickup>())
            {
                if (pickup.Item != item || pickup.GetComponentInParent<PlayerHands>() != null) continue;
                if (pickup.GetComponentInParent<Tray>() != null || pickup.GetComponentInParent<IFoodHolder>() != null) continue;
                return pickup;
            }
            return null;
        }

        /// <summary>트레이에 올리지 않은 <paramref name="item"/> 하나를 없앤다. 없으면 false.</summary>
        public bool RemoveOne(ItemData item)
        {
            foreach (var pickup in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
            {
                if (pickup.Item != item || pickup.GetComponentInParent<Tray>() != null) continue;
                var holder = pickup.GetComponentInParent<IFoodHolder>();
                var sub = Hands.Inventory.SubSlot;
                // 서브칸의 물건만 꺼져 있다. 그 밖의 꺼진 것은 이미 치우는 중이다.
                if (!pickup.gameObject.activeInHierarchy && (sub == null || sub.View != pickup.gameObject)) continue;

                if (holder != null) holder.DiscardFood();
                else
                {
                    Hands.Remove(pickup.gameObject);
                    pickup.gameObject.SetActive(false);
                    pickup.transform.SetParent(null);
                    Object.Destroy(pickup.gameObject);
                }
                return true;
            }
            return false;
        }

        /// <summary>포장 안에 <paramref name="contents"/>가 든 <paramref name="packed"/>를 손에서 뜯는다. 뜯을 수 없으면 false.</summary>
        public bool Unwrap(ItemData packed, ItemData contents)
        {
            if (packed.Prefab == null || !packed.Prefab.TryGetComponent(out Packaged wrapped) || wrapped.Contents != contents)
                return false;

            var held = Give(packed);
            if (Hands.Inventory.SubSlot != null)
            {
                Hands.Swap();
                PutDownMain();
                Hands.Swap();
            }
            return held.View.GetComponent<Packaged>().UnwrapInHands(Hands);
        }

        /// <summary>튜토리얼 주문을 접수하고 영수증을 픽업존에 올려 그 자리를 돌려준다.</summary>
        public PickupZone EnsureZone()
        {
            if (Order == null) return null;
            var zone = Orders.ZoneOf(Order);
            if (zone != null) return zone;

            Orders.Accept(Order);
            Receipt receipt = FindReceipt();
            if (receipt == null)
            {
                Orders.Reprint(Order);
                receipt = FindReceipt();
            }
            Printer.FinishPrinting();

            foreach (var candidate in Object.FindObjectsByType<PickupZone>())
                if (candidate.Bill == null && (zone == null || string.CompareOrdinal(candidate.name, zone.name) < 0))
                    zone = candidate;
            if (zone == null || receipt == null) return null;

            var instance = new ItemInstance(receipt.GetComponent<ItemPickup>().Item, receipt.gameObject);
            Hands.Place(instance, zone.Tray.transform.position);
            zone.Receive(instance);
            return zone;
        }

        private Receipt FindReceipt()
        {
            foreach (var receipt in Object.FindObjectsByType<Receipt>())
                if (receipt.Order == Order) return receipt;
            return null;
        }

        /// <summary><paramref name="item"/>을 주문 수만큼 트레이에 올린다.</summary>
        public void FillTray(ItemData item)
        {
            var zone = EnsureZone();
            if (zone == null) return;

            Orders.ContentsOf(Order).TryGetValue(item, out int have);
            for (int i = have; i < Required(item); i++)
            {
                // 손에 든 것부터 쓴다.
                GameObject view;
                var main = Hands.Inventory.MainSlot;
                var sub = Hands.Inventory.SubSlot;
                if (main != null && main.Data == item) view = main.View;
                else if (sub != null && sub.Data == item) view = sub.View;
                else
                {
                    var loose = FindLoose(item);
                    view = loose != null ? loose.gameObject : Spawn(item);
                }

                var instance = new ItemInstance(item, view);
                int slot = zone.Tray.transform.childCount;
                var offset = new Vector3((slot % 4 - 1.5f) * 0.18f, 0f, (slot / 4 % 2 - 0.5f) * 0.2f);
                Hands.Place(instance, zone.Tray.transform.position + offset);
                zone.Receive(instance);
            }
        }
    }
}
