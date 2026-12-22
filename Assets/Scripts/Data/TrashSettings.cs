using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>쓰레기통 용량과 비우기 시간.</summary>
    [CreateAssetMenu(fileName = "TrashSettings", menuName = "CinemaRush/Trash Settings")]
    public class TrashSettings : ScriptableObject
    {
        [Tooltip("비우기 전까지 담을 수 있는 물건 수")]
        [SerializeField, Min(1)] private int capacity = 5;

        [Tooltip("통을 비우는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float emptySeconds = 3f;

        public int Capacity => capacity;
        public float EmptySeconds => emptySeconds;
    }
}
