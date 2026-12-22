using CinemaRush.Player;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 손에 든 물건과 합쳐질 수 있는 물건. 조합되는 물건을 들고 바라보면 <see cref="ItemPickup"/>이 [F] 안내를 띄운다.
    /// </summary>
    public interface ICombinable
    {
        bool CanCombine(PlayerHands hands);

        /// <summary>호버 UI에 표시할 설명.</summary>
        string CombineDescription { get; }

        /// <summary><see cref="CanCombine"/>이 true일 때만 호출한다.</summary>
        void Combine(PlayerHands hands);
    }
}
