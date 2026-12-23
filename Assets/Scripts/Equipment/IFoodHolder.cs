namespace CinemaRush.Kitchen
{
    /// <summary>안에 음식을 담는 설비. 음식을 밖에서 없앨 때는 이쪽을 통해 상태를 함께 비운다.</summary>
    public interface IFoodHolder
    {
        /// <summary>안에 든 음식의 신선도. 비었거나 상하지 않는 음식이면 null.</summary>
        Perishable HeldFood { get; }

        void DiscardFood();
    }
}
