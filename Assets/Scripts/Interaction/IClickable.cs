namespace CinemaRush.Interaction
{
    /// <summary>주울 수 있는 물건 중 [좌클릭]에도 반응하는 것. <see cref="ItemPickup"/>이 대신 전달한다.</summary>
    public interface IClickable
    {
        /// <summary>호버 UI에 표시할 설명. 지금은 누를 수 없으면 null.</summary>
        string ClickDescription { get; }

        /// <summary><see cref="ClickDescription"/>이 null이 아닐 때만 호출한다.</summary>
        void Click();
    }
}
