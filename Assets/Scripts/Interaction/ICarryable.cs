namespace CinemaRush.Interaction
{
    /// <summary>손에 들 수 있는 물건(재료, 컵, 트레이 등)이 구현한다.</summary>
    public interface ICarryable
    {
        /// <summary>플레이어 손에 들렸을 때.</summary>
        void OnPicked();

        /// <summary>손에서 내려놓거나 버려졌을 때.</summary>
        void OnDropped();
    }
}
