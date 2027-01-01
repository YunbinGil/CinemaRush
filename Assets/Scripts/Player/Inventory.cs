using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Player
{
    /// <summary>
    /// 메인·서브 두 칸의 슬롯 상태. 월드 오브젝트는 다루지 않고 상태 변경만 책임진다.
    /// </summary>
    public class Inventory
    {
        public ItemInstance MainSlot { get; private set; }
        public ItemInstance SubSlot { get; private set; }

        public bool HasFreeSlot => !IsHeavy && (MainSlot == null || SubSlot == null);

        /// <summary>두 손으로 드는 무거운 것을 들고 있는지. 그동안은 다른 것을 들거나 슬롯을 바꾸지 못한다.</summary>
        public bool IsHeavy => Heavy(MainSlot);

        private static bool Heavy(ItemInstance item) => item != null && item.Data != null && item.Data.Kind == ItemKind.Refill;

        /// <summary>슬롯 내용이 바뀔 때마다 호출된다.</summary>
        public event Action Changed;

        /// <summary>메인이 비어 있으면 메인에, 아니면 서브에 넣는다. 둘 다 차 있으면 false.</summary>
        public bool TryAdd(ItemInstance item)
        {
            if (item == null || IsHeavy || (Heavy(item) && (MainSlot != null || SubSlot != null))) return false;

            if (MainSlot == null) MainSlot = item;
            else if (SubSlot == null) SubSlot = item;
            else return false;

            Changed?.Invoke();
            return true;
        }

        /// <summary>같은 오브젝트를 담은 슬롯의 내용을 <paramref name="item"/>으로 바꾼다. 들고 있지 않으면 false.</summary>
        public bool Replace(ItemInstance item)
        {
            if (item == null) return false;

            if (MainSlot != null && MainSlot.View == item.View) MainSlot = item;
            else if (SubSlot != null && SubSlot.View == item.View) SubSlot = item;
            else return false;

            Changed?.Invoke();
            return true;
        }

        /// <summary>메인과 서브를 맞바꾼다. 한쪽이 비어 있어도 동작한다.</summary>
        public void Swap()
        {
            if ((MainSlot == null && SubSlot == null) || IsHeavy) return;

            (MainSlot, SubSlot) = (SubSlot, MainSlot);
            Changed?.Invoke();
        }

        /// <summary>메인 슬롯의 물건을 꺼내 슬롯을 비운다. 비어 있으면 null. 서브는 자동으로 올라오지 않는다.</summary>
        public ItemInstance TakeMain()
        {
            ItemInstance item = MainSlot;
            if (item == null) return null;

            MainSlot = null;
            Changed?.Invoke();
            return item;
        }

        /// <summary>어느 슬롯에 있든 <paramref name="view"/>를 뺀다. 들고 있지 않으면 false.</summary>
        public bool Remove(GameObject view)
        {
            if (MainSlot != null && MainSlot.View == view) MainSlot = null;
            else if (SubSlot != null && SubSlot.View == view) SubSlot = null;
            else return false;

            Changed?.Invoke();
            return true;
        }

        /// <summary>메인 슬롯의 물건을 버린다. 버려진 물건을 돌려주며, 오브젝트 처리는 호출자가 한다.</summary>
        public ItemInstance Discard() => TakeMain();
    }
}
