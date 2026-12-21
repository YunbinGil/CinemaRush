using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Player
{
    /// <summary>
    /// 손에 든 물건 하나. 정의(<see cref="ItemData"/>)와 월드에 실제로 존재하는 오브젝트를 묶는다.
    /// 조리 상태 등 인스턴스별 상태는 이후 이슈에서 여기에 추가한다.
    /// </summary>
    public class ItemInstance
    {
        public ItemData Data { get; }
        public GameObject View { get; }

        public ItemInstance(ItemData data, GameObject view)
        {
            Data = data;
            View = view;
        }
    }
}
