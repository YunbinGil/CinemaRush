using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>팝콘통 크기. 통마다 완충에 필요한 퍼담기 횟수가 다르다.</summary>
    public enum BucketSize
    {
        Regular,
        Large,
    }

    /// <summary>원형 게이지에서 침이 멈춘 구역.</summary>
    public enum ScoopZone
    {
        Red,
        White,
        Black,
    }

    /// <summary>
    /// 팝콘 퍼담기 미니게임 수치. [F]를 누르고 있는 동안 침이 돌고, 떼는 순간 멈춘 구역으로 이번 퍼담기의 효율이 정해진다.
    /// 구역과 통 크기마다 "통을 가득 채우는 데 필요한 총 퍼담기 횟수"가 다르고, 한 번 퍼담을 때마다 1/횟수 만큼 찬다.
    /// </summary>
    [CreateAssetMenu(fileName = "PopcornScoopSettings", menuName = "CinemaRush/Popcorn Scoop Settings")]
    public class PopcornScoopSettings : ScriptableObject
    {
        [Header("게이지")]
        [Tooltip("누르고 있는 동안 침이 한 바퀴 도는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.2f)] private float secondsPerRevolution = 0.9f;
        [Tooltip("빨간 구역의 각도(도)")]
        [SerializeField, Range(5f, 120f)] private float redDegrees = 40f;
        [Tooltip("흰 구역의 각도(도). 빨간 구역을 감싸며 빨간 구역보다 커야 한다. 나머지는 검은 구역")]
        [SerializeField, Range(10f, 270f)] private float whiteDegrees = 120f;
        [Tooltip("침을 멈춘 뒤 결과 문구를 보여 주는 시간(초)")]
        [SerializeField, Min(0f)] private float resultSeconds = 0.6f;

        [Header("통을 가득 채우는 데 필요한 총 퍼담기 횟수 (구역 × 통 크기)")]
        [SerializeField, Min(1)] private int redLarge = 1;
        [SerializeField, Min(1)] private int redRegular = 1;
        [SerializeField, Min(1)] private int whiteLarge = 2;
        [SerializeField, Min(1)] private int whiteRegular = 1;
        [SerializeField, Min(1)] private int blackLarge = 3;
        [SerializeField, Min(1)] private int blackRegular = 2;

        [Header("팝퍼기에서 빠지는 알갱이 수(통 하나를 가득 채울 때)")]
        [SerializeField, Min(1)] private int piecesRegular = 200;
        [SerializeField, Min(1)] private int piecesLarge = 400;

        public float SecondsPerRevolution => secondsPerRevolution;
        public float RedDegrees => redDegrees;
        public float WhiteDegrees => Mathf.Max(whiteDegrees, redDegrees);
        public float ResultSeconds => resultSeconds;

        /// <summary>이 구역에서 통을 가득 채우는 데 필요한 총 퍼담기 횟수(이번 한 번 포함).</summary>
        public int ScoopsNeeded(ScoopZone zone, BucketSize size)
        {
            bool large = size == BucketSize.Large;
            return zone switch
            {
                ScoopZone.Red => large ? redLarge : redRegular,
                ScoopZone.White => large ? whiteLarge : whiteRegular,
                _ => large ? blackLarge : blackRegular,
            };
        }

        /// <summary>통 하나를 가득 채울 때 팝퍼기에서 빠지는 알갱이 수.</summary>
        public int PiecesFor(BucketSize size) => size == BucketSize.Large ? piecesLarge : piecesRegular;
    }
}
