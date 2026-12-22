using CinemaRush.Player;

namespace CinemaRush.Interaction
{
    /// <summary>[C]로 물건을 내려놓으면 그 물건을 받아 가는 표면(트레이 등).</summary>
    public interface IPlacementSurface
    {
        void Receive(ItemInstance item);
    }
}
