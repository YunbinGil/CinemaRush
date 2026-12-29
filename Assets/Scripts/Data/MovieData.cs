using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>영화 등급. 청불만 입장 때 신분증을 본다(#30).</summary>
    public enum MovieRating
    {
        All,
        Age12,
        Age15,
        Adult,
    }

    /// <summary>상영하는 영화 하나. 제목은 가상으로만 짓는다.</summary>
    [CreateAssetMenu(fileName = "Movie_", menuName = "CinemaRush/Movie Data")]
    public class MovieData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [Tooltip("표에 작게 적는 영문 제목")]
        [SerializeField] private string englishTitle;
        [SerializeField] private MovieRating rating;
        [Tooltip("상영 시간(게임 분)")]
        [SerializeField, Min(1)] private int runMinutes = 90;
        [SerializeField, Min(0)] private int ticketPrice = 12000;

        [Tooltip("판권 값(원). 0이면 처음부터 갖고 있다")]
        [SerializeField, Min(0)] private int purchaseCost;
        [Tooltip("판권을 사면 오르는 평판")]
        [SerializeField, Range(0f, 5f)] private float purchaseReputation;
        [Tooltip("포스터와 시간표 블록의 색")]
        [SerializeField] private Color posterColor = new Color(0.3f, 0.45f, 0.65f);

        public int PurchaseCost => purchaseCost;
        public float PurchaseReputation => purchaseReputation;
        public Color PosterColor => posterColor;
        public string Id => id;
        public string Title => title;
        public string EnglishTitle => englishTitle;
        public MovieRating Rating => rating;
        public int RunMinutes => runMinutes;
        public int TicketPrice => ticketPrice;
    }
}
