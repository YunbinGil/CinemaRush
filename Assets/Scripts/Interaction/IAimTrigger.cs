namespace CinemaRush.Interaction
{
    /// <summary>
    /// 트리거 콜라이더로 조준하는 <see cref="IInteractable"/>. 사람을 막지 않아야 하는 대상(열리는 문 자리 등)에 붙인다.
    /// 조작할 수 있을 때만 조준되고, 그때는 뒤의 콜라이더보다 먼저 잡힌다.
    /// </summary>
    public interface IAimTrigger
    {
    }
}
