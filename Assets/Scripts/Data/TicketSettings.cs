using System;
using System.Collections.Generic;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>카운터에서 표를 사는 손님의 수치와 말. 평점과 확률은 <see cref="BalanceTable"/>에 있다.</summary>
    [CreateAssetMenu(fileName = "TicketSettings", menuName = "CinemaRush/Ticket Settings")]
    public class TicketSettings : ScriptableObject
    {
        [Serializable]
        private struct Misheard
        {
            public MovieData movie;
            [TextArea] public string line;
        }

        [Tooltip("상영이 시작하고 몇 게임 분 뒤에 손님이 올지")]
        [SerializeField] private Vector2 visitWindow = new Vector2(5f, 40f);
        [SerializeField, Min(1f)] private float patienceSeconds = 45f;
        [Tooltip("틀린 표를 고를 때마다 줄어드는 인내심 비율")]
        [SerializeField, Range(0f, 1f)] private float wrongPickPenalty = 0.35f;
        [Tooltip("점심 즈음으로 치는 시작 시각(자정부터 게임 분)")]
        [SerializeField] private Vector2Int lunchWindow = new Vector2Int(690, 810);
        [SerializeField, Min(1f)] private float lineSeconds = 5f;
        [SerializeField, Min(1f)] private float repeatSeconds = 12f;
        [SerializeField] private Sprite icon;

        [Header("말 ({0}은 영화 제목이나 시각)")]
        [SerializeField] private string prompt = "표 끊어 주기";
        [SerializeField] private string titleLine = "「{0}」 한 장 주세요.";
        [SerializeField] private string timeLine = "{0} 거 한 장 주세요.";
        [SerializeField] private string earliestLine = "제일 빠른 걸로 하나 주세요.";
        [SerializeField] private string latestLine = "제일 늦은 걸로 주세요.";
        [SerializeField] private string lunchLine = "점심 즈음 거 있어요?";
        [SerializeField] private string wrongLine = "그거 말고요.";
        [SerializeField] private string soldLine = "감사합니다!";
        [SerializeField] private string giveUpLine = "됐어요, 다음에 볼게요.";
        [Tooltip("제목을 헷갈려 말하는 문장. 없는 영화는 이 방식으로 묻지 않는다")]
        [SerializeField] private List<Misheard> misheard = new List<Misheard>();

        public Vector2 VisitWindow => visitWindow;
        public float PatienceSeconds => patienceSeconds;
        public float WrongPickPenalty => wrongPickPenalty;
        public Vector2Int LunchWindow => lunchWindow;
        public float LineSeconds => lineSeconds;
        public float RepeatSeconds => repeatSeconds;
        public Sprite Icon => icon;
        public string Prompt => prompt;
        public string TitleLine(string title) => string.Format(titleLine, title);
        public string TimeLine(int minute) => string.Format(timeLine, $"{minute / 60}시{(minute % 60 == 0 ? "" : $" {minute % 60}분")}");
        public string EarliestLine => earliestLine;
        public string LatestLine => latestLine;
        public string LunchLine => lunchLine;
        public string WrongLine => wrongLine;
        public string SoldLine => soldLine;
        public string GiveUpLine => giveUpLine;

        /// <summary>그 영화를 헷갈려 말하는 문장. 없으면 null.</summary>
        public string MisheardLine(MovieData movie)
        {
            foreach (var entry in misheard)
                if (entry.movie == movie) return entry.line;
            return null;
        }
    }
}
