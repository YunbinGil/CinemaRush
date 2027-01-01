using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>
    /// 물건을 제자리로 가져오는 <see cref="IInteractable"/>. 조준하는 동안 돌아올 자리에 반투명 미리보기를 띄운다.
    /// </summary>
    public interface IHomePreview
    {
        /// <summary>지금 가져올 수 있는 물건과 돌아갈 자리를 <paramref name="into"/>에 더한다.</summary>
        void AddHomePoses(List<HomePose> into);
    }

    public readonly struct HomePose
    {
        public readonly Transform Item;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        public HomePose(Transform item, Vector3 position, Quaternion rotation)
        {
            Item = item;
            Position = position;
            Rotation = rotation;
        }
    }
}
