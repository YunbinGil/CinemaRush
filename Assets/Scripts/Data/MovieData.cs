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

        public string Id => id;
        public string Title => title;
        public string EnglishTitle => englishTitle;
        public MovieRating Rating => rating;
        public int RunMinutes => runMinutes;
        public int TicketPrice => ticketPrice;
    }
}
