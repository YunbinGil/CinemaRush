namespace CinemaRush.Interaction
{
    /// <summary>품목 이름 대신 다른 말로 줍기를 안내하는 물건(뚜껑 덮은 음료 컵).</summary>
    public interface IOwnPickupName
    {
        /// <summary>줍기 안내에 쓸 이름. null이면 품목 이름을 쓴다.</summary>
        string PickupName { get; }
    }
}
