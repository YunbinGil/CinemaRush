using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>쓰는 동안 두 손이 잡는 자리를 스스로 정하는 물건(빗자루와 쓰레받기).</summary>
    public interface ITwoHandGrip
    {
        /// <summary>지금 두 손으로 잡고 있어야 하는지.</summary>
        bool Gripping { get; }

        /// <summary>잡는 자리(월드). 오른손 1, 왼손 -1.</summary>
        Vector3 GripPoint(float side);
    }
}
