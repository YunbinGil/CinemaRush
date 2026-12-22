using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 퍼담기 타이밍 미니게임 수치. 퍼담을 때마다 한 판씩 한다.
    /// 침이 구간 안에서 멈추면 한 번에 가득, 벗어나면 반만 담겨 한 번 더 해야 한다.
    /// </summary>
    [CreateAssetMenu(fileName = "ScoopSettings", menuName = "CinemaRush/Scoop Settings")]
    public class ScoopSettings : ScriptableObject
    {
        [Tooltip("침이 한 바퀴 도는 데 걸리는 시간(초). 작을수록 빠르다")]
        [SerializeField, Min(0.1f)] private float secondsPerRevolution = 0.9f;
        [Tooltip("성공 구간(빨강)의 각도(도)")]
        [SerializeField, Range(5f, 180f)] private float redDegrees = 50f;
        [Tooltip("컵이 가득 차는 데 필요한 양")]
        [SerializeField, Min(1)] private int fullPoints = 2;
        [Tooltip("구간 안에서 멈췄을 때 담기는 양")]
        [SerializeField, Min(1)] private int hitPoints = 2;
        [Tooltip("구간을 벗어났을 때 담기는 양")]
        [SerializeField, Min(1)] private int missPoints = 1;
        [Tooltip("침을 멈춘 뒤 결과 문구를 보여 주는 시간(초)")]
        [SerializeField, Min(0f)] private float resultSeconds = 0.6f;

        public float SecondsPerRevolution => secondsPerRevolution;
        public float RedDegrees => redDegrees;
        public int FullPoints => fullPoints;
        public int HitPoints => hitPoints;
        public int MissPoints => missPoints;
        public float ResultSeconds => resultSeconds;
    }
}
