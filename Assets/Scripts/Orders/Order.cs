using System.Collections.Generic;
using CinemaRush.Data;

namespace CinemaRush.Orders
{
    /// <summary>주문 상태. 수령했거나 떠난 주문은 목록에서 빠지므로 상태가 따로 없다.</summary>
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

        /// <summary>이 줄의 금액. 콤보는 콤보 가격을 쓴다.</summary>
        public int Price => (Combo != null ? Combo.Price : Item.Price) * Count;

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
        /// <summary>손님이 기다려 주는 시간(초).</summary>
        public float Patience { get; }
        /// <summary>남은 인내심(초). 호출하면 더 줄지 않는다.</summary>
        public float Remaining { get; internal set; }
        public OrderState State { get; internal set; }

        public Order(int number, IReadOnlyList<OrderLine> lines, float patience)
        {
            Number = number;
            Lines = lines;
            Patience = patience;
            Remaining = patience;
        }

        /// <summary>탄산이 든 주문인지. 탄산은 디스펜서가 켜져 있어야 내줄 수 있다. 병 음료는 세지 않는다.</summary>
        public bool HasSoda
        {
            get
            {
                foreach (var line in Lines)
                foreach (var (item, _) in line.Menus())
                    if (item.Category == MenuCategory.Drink) return true;
                return false;
            }
        }

        /// <summary>정상 수령 때 받는 주문 금액.</summary>
        public int Price
        {
            get
            {
                int sum = 0;
                foreach (var line in Lines) sum += line.Price;
                return sum;
            }
        }
    }
}
