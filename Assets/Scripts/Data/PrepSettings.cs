using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>영업 준비 수치: 준비하지 않은 머신의 예열 시간과 예열 중 깜빡임.</summary>
    [CreateAssetMenu(fileName = "PrepSettings", menuName = "CinemaRush/Prep Settings")]
    public class PrepSettings : ScriptableObject
    {
        [Tooltip("영업 중에 전원을 켜거나 꺼진 머신을 처음 쓸 때의 예열 시간(초)")]
        [SerializeField, Min(0.1f)] private float warmupSeconds = 10f;
        [Tooltip("예열 중 화면·램프가 깜빡이는 간격(초)")]
        [SerializeField, Min(0.05f)] private float blinkSeconds = 0.2f;

        public float WarmupSeconds => warmupSeconds;
        public float BlinkSeconds => blinkSeconds;
    }
}
