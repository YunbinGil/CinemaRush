using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>손에 든 채 키 하나로 쓰는 도구. 조준한 대상이 그 키를 받지 않을 때 불린다.</summary>
    public interface IHeldUsable
    {
        InteractKey UseKey { get; }

        /// <param name="view">보는 카메라. 앞쪽(+Z)이 화면 가운데다.</param>
        void Use(Transform view);
    }
}
