using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>청불 검표에 오는 손님 유형.</summary>
    public enum VisitorKind
    {
        /// <summary>들어가도 되는 손님.</summary>
        Legit,
        /// <summary>나이가 모자란다.</summary>
        Underage,
        /// <summary>남의 신분증. 사진이 다른 사람이다.</summary>
        Borrowed,
        /// <summary>위조 신분증. 홀로그램이 없다.</summary>
        Forged,
    }

    /// <summary>청불 검표의 확률과 나이 기준.</summary>
    [CreateAssetMenu(fileName = "AgeCheckSettings", menuName = "CinemaRush/Age Check Settings")]
    public class AgeCheckSettings : ScriptableObject
    {
        [Header("손님 유형 비중")]
        [SerializeField, Min(0f)] private float legitWeight = 0.7f;
        [SerializeField, Min(0f)] private float underageWeight = 0.12f;
        [SerializeField, Min(0f)] private float borrowedWeight = 0.1f;
        [SerializeField, Min(0f)] private float forgedWeight = 0.08f;

        [Header("나이 (올해 - 출생연도)")]
        [Tooltip("신분증에 적는 나이를 계산하는 올해")]
        [SerializeField] private int currentYear = 2027;
        [SerializeField, Min(1)] private int minAge = 19;
        [Tooltip("미성년 손님의 나이")]
        [SerializeField] private Vector2Int underageRange = new Vector2Int(16, 18);
        [Tooltip("성인 손님의 나이")]
        [SerializeField] private Vector2Int adultRange = new Vector2Int(19, 34);

        [Header("신분증 이름")]
        [SerializeField] private string[] familyNames = { "김", "이", "박", "최", "정", "강", "조", "윤" };
        [SerializeField] private string[] givenNames = { "하늘", "도윤", "서연", "지우", "민준", "수아", "현우", "예린" };

        [Header("결과")]
        [Tooltip("들어가면 안 되는 손님을 거절했을 때 오르는 평판")]
        [SerializeField] private float caughtStars = 0.05f;

        public int CurrentYear => currentYear;
        public int MinAge => minAge;
        public float CaughtStars => caughtStars;

        public VisitorKind NextKind()
        {
            float roll = Random.value * (legitWeight + underageWeight + borrowedWeight + forgedWeight);
            if ((roll -= underageWeight) < 0f) return VisitorKind.Underage;
            if ((roll -= borrowedWeight) < 0f) return VisitorKind.Borrowed;
            if ((roll -= forgedWeight) < 0f) return VisitorKind.Forged;
            return VisitorKind.Legit;
        }

        public string NextName() =>
            familyNames[Random.Range(0, familyNames.Length)] + givenNames[Random.Range(0, givenNames.Length)];

        public int NextBirthYear(bool underage)
        {
            var range = underage ? underageRange : adultRange;
            return currentYear - Random.Range(range.x, range.y + 1);
        }
    }
}
