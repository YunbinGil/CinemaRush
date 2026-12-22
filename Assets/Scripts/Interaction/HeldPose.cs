using UnityEngine;

namespace CinemaRush.Interaction
{
    /// <summary>납작한 물건처럼 기본 자세로는 잘 안 보이는 것을 손에 들었을 때 세워 준다.</summary>
    public class HeldPose : MonoBehaviour, ICarryable
    {
        [Header("손에 들었을 때의 자세(손 위치 기준)")]
        [SerializeField] private Vector3 position;
        [SerializeField] private Vector3 euler;

        public void OnPicked()
        {
            transform.localPosition = position;
            transform.localRotation = Quaternion.Euler(euler);
        }

        public void OnDropped() { }
    }
}
