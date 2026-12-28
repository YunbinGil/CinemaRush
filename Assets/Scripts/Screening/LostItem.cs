using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Screening
{
    public enum LostItemState
    {
        /// <summary>좌석에 남았거나 주운 채로 아직 보관하지 않았다.</summary>
        Left,
        /// <summary>보관함에 한 번이라도 넣었다. 다시 꺼내도 그대로다.</summary>
        Stored,
        /// <summary>쓰레기통에 버렸다.</summary>
        Thrown,
        /// <summary>주인이 다녀가 정산에 남겼다.</summary>
        Closed,
    }

    /// <summary>주인이 다녀간 상황. 무전 알림에 쓴다.</summary>
    public enum OwnerVisit
    {
        Came,
        /// <summary>물건을 돌려받았다.</summary>
        Returned,
        /// <summary>기다리다 떠났다.</summary>
        GaveUp,
        /// <summary>버려진 것을 알고 떠났다.</summary>
        FoundThrown,
        /// <summary>보관된 것이 없어 떠났다.</summary>
        FoundNothing,
    }

    /// <summary>오늘 나온 분실물 하나. 내용은 <see cref="LostItemManager"/>만 바꾼다.</summary>
    public class LostItem
    {
        internal LostItem(ItemData data, GameObject view)
        {
            Data = data;
            View = view;
        }

        public ItemData Data { get; }
        /// <summary>버렸거나 돌려준 뒤에는 파괴되어 있다.</summary>
        public GameObject View { get; }
        public LostItemState State { get; internal set; }
        /// <summary>주인이 올 시각(자정부터 게임 분). 오지 않으면 무한대.</summary>
        public float VisitAt { get; internal set; } = float.PositiveInfinity;
    }
}
