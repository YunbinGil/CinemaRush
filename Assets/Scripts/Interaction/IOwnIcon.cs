using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>품목 그림 대신 저마다의 그림을 슬롯에 띄우는 물건(얼굴이 박힌 명찰).</summary>
    public interface IOwnIcon
    {
        /// <summary>null이면 품목 그림을 쓴다.</summary>
        Sprite Icon { get; }
    }
}
