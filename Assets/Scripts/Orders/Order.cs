using System.Collections.Generic;
using CinemaRush.Data;

namespace CinemaRush.Orders
{
    /// <summary>주문 상태. 수령 판정 이후 상태는 수령 기능에서 더한다.</summary>
    public enum OrderState
    {
        Waiting,
        Accepted,
        Called,
    }

    /// <summary>주문의 한 줄. 콤보면 <see cref="Combo"/>, 단품이면 <see cref="Item"/>만 채운다.</summary>
    public class OrderLine
    {
        public ComboData Combo { get; }
        public MenuItemData Item { get; }
        public int Count { get; }

        public OrderLine(ComboData combo, int count)
        {
            Combo = combo;
            Count = count;
        }

        public OrderLine(MenuItemData item, int count)
        {
            Item = item;
            Count = count;
        }

        public string DisplayName => Combo != null ? Combo.DisplayName : Item.DisplayName;

        /// <summary>실제로 만들어야 하는 메뉴와 수량. 콤보는 구성 품목에 주문 수를 곱한다.</summary>
        public IEnumerable<(MenuItemData item, int count)> Menus()
        {
            if (Combo == null)
            {
                yield return (Item, Count);
                yield break;
            }
            foreach (var part in Combo.Parts)
                yield return (part.item, part.count * Count);
        }
    }

    public class Order
    {
        public int Number { get; }
        public IReadOnlyList<OrderLine> Lines { get; }
        /// <summary>손님이 기다려 주는 시간(초). 줄어드는 처리는 손님 기능에서 붙인다.</summary>
        public float Patience { get; }
        public OrderState State { get; internal set; }

        public Order(int number, IReadOnlyList<OrderLine> lines, float patience)
        {
            Number = number;
            Lines = lines;
            Patience = patience;
        }
    }
}
