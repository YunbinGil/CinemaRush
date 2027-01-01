using System;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Interaction;
using CinemaRush.Kitchen;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 컴플레인을 해결할 물건이 남았는지 본다. 재고 수와, 이미 꺼내 손·카운터·트레이에 둔 것을 함께 친다.
    /// </summary>
    public static class ComplaintSupplies
    {
        /// <summary>해결할 수 있는지 다시 보는 간격(초).</summary>
        public const float CheckSeconds = 1f;

        /// <summary>재고 관리자가 없는 씬에서는 항상 있다고 친다.</summary>
        public static bool InStock(ItemData item) =>
            StockManager.Instance == null || StockManager.Instance.GetCount(item) > 0;

        /// <summary>꺼내 둔 물건 가운데 <paramref name="match"/>에 맞고 쓸 수 있는 것이 있는지.</summary>
        public static bool AnyOut(Predicate<ItemPickup> match)
        {
            // 서브 칸의 물건은 꺼져 있어 꺼진 것까지 찾는다.
            foreach (var pickup in UnityEngine.Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
            {
                // 손님이 든 것과, 손님에게 넘기려고 잠근 트레이의 것은 쓸 수 없다.
                if (pickup.GetComponentInParent<Customer>(true) != null) continue;
                var parent = pickup.transform.parent;
                if (parent != null && parent.TryGetComponent(out Tray tray) && tray.Locked) continue;
                if (match(pickup)) return true;
            }
            return false;
        }
    }
}
