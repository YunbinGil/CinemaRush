namespace CinemaRush.Interaction
{
    /// <summary>손에 든 채 동작하는 물건(팝콘통, 옥수수 컵). 동작이 끝나기 전에는 플레이어가 다른 조작을 하지 못한다.</summary>
    public interface IHeldBusy
    {
        bool IsBusy { get; }
    }
}
