using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>2일차 어셔 튜토리얼에서 정해 놓고 일어나는 일.</summary>
    [CreateAssetMenu(fileName = "UsherTrainingSettings", menuName = "CinemaRush/Tutorial/Usher Training Settings")]
    public class UsherTrainingSettings : ScriptableObject
    {
        [Tooltip("튜토리얼을 진행하는 일차")]
        [SerializeField, Min(1)] private int day = 2;

        [Header("상영")]
        [Tooltip("청불 영화를 편성한다")]
        [SerializeField] private MovieData movie;
        [Tooltip("관 번호. 0이 1관")]
        [SerializeField, Min(0)] private int room;

        [Header("검표")]
        [Tooltip("줄에 오는 손님 유형을 순서대로")]
        [SerializeField] private VisitorKind[] visitors =
            { VisitorKind.Legit, VisitorKind.Underage, VisitorKind.Legit, VisitorKind.Borrowed, VisitorKind.Forged, VisitorKind.Legit };
        [SerializeField, TextArea] private string legitHint = "이 손님은 들어올 수 있어요. 다시 봐요.";
        [SerializeField, TextArea] private string underageHint = "아직 만 19세가 안 됐어요. 출생연도를 다시 봐요.";
        [SerializeField, TextArea] private string borrowedHint = "사진과 손님 얼굴이 달라요. 다시 봐요.";
        [SerializeField, TextArea] private string forgedHint = "진짜 신분증에는 홀로그램이 있어요. 다시 봐요.";

        [Header("점검")]
        [Tooltip("상영이 시작되면 관이 이 온도가 된다(평소 범위 밖)")]
        [SerializeField] private float temperature = 27f;
        [SerializeField, TextArea] private string reportHint = "온도가 높아요. 숫자키 [2] '온도'만 골라 다시 보고해요.";

        [Tooltip("에어컨을 맞춘 뒤 다시 재고 나서 영사기가 고장 나기까지(초)")]
        [SerializeField, Min(0f)] private float faultDelaySeconds = 3f;

        [Header("청소")]
        [Tooltip("상영이 끝나면 좌석에 차례로 남기는 것")]
        [SerializeField] private SeatEventKind[] leftovers =
            { SeatEventKind.Popcorn, SeatEventKind.Sheet, SeatEventKind.Drink, SeatEventKind.Trash, SeatEventKind.LostItem };

        public int Day => day;
        public MovieData Movie => movie;
        public int Room => room;
        public VisitorKind[] Visitors => visitors;
        public SeatEventKind[] Leftovers => leftovers;
        public float Temperature => temperature;
        public float FaultDelaySeconds => faultDelaySeconds;
        public string ReportHint => reportHint;

        public string Hint(VisitorKind kind) => kind switch
        {
            VisitorKind.Underage => underageHint,
            VisitorKind.Borrowed => borrowedHint,
            VisitorKind.Forged => forgedHint,
            _ => legitHint,
        };
    }
}
