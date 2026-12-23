using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>들었을 때 손을 평소 자리에서 옮겨야 하는 물건. 종이처럼 손가락이 앞을 가리는 것에 쓴다.</summary>
    public interface IHandOffset
    {
        /// <summary>손 위치 기준(m). +Z는 카메라에서 먼 쪽.</summary>
        Vector3 HandOffset { get; }
    }
}
