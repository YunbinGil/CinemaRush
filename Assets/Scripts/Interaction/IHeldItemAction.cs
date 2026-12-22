namespace CinemaRush.Interaction
{
    /// <summary>
    /// 손에 든 물건 자체를 써서 하는 조작(퍼담기, 붓기)을 받는 대상.
    /// 이런 조작에서는 든 손이 물건을 따라 움직이고, 다른 손은 뻗지 않는다.
    /// </summary>
    public interface IHeldItemAction
    {
        bool UsesHeldItem(InteractKey key);
    }
}
