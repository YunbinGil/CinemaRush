using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>눅눅한 팝콘을 바꿔 달라는 손님의 시간과 대사. 확률과 평점은 <see cref="BalanceTable"/>에 있다.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Popcorn Complaint Settings")]
    public class PopcornComplaintSettings : ScriptableObject
    {
        [Tooltip("상영이 시작하고 손님이 오기까지의 게임 분 범위")]
        [SerializeField] private Vector2 visitWindow = new Vector2(5f, 40f);
        [Tooltip("맨 앞에 선 손님이 기다리는 시간(실제 초). 새로 퍼 담을 시간이 있어야 한다")]
        [SerializeField, Min(5f)] private float patienceSeconds = 60f;
        [SerializeField, Min(1f)] private float lineSeconds = 5f;
        [Tooltip("같은 말을 다시 하는 간격(초)")]
        [SerializeField, Min(2f)] private float repeatSeconds = 12f;
        [Tooltip("손님 머리 위 말풍선의 그림")]
        [SerializeField] private Sprite icon;

        [Tooltip("손님이 들고 오는 눅눅한 팝콘통")]
        [SerializeField] private ItemData largeBucket;
        [SerializeField] private ItemData regularBucket;
        [Tooltip("새 팝콘을 튀기는 데 드는 옥수수")]
        [SerializeField] private ItemData corn;
        [Tooltip("받아 주는 팝콘. 맛이 늘어도 이 이벤트는 오리지널만 쓴다")]
        [SerializeField] private ItemData largePopcorn;
        [SerializeField] private ItemData regularPopcorn;

        [Header("대사")]
        [SerializeField] private string prompt = "새 팝콘 건네기";
        [SerializeField] private string largeLine = "팝콘이 눅눅해요. 라지로 새로 주세요.";
        [SerializeField] private string regularLine = "팝콘이 눅눅해요. 레귤러로 새로 주세요.";
        [SerializeField] private string thanksLine = "감사합니다!";
        [SerializeField] private string giveUpLine = "됐어요. 그냥 갈게요.";
        [Tooltip("재고가 떨어져 해결할 수 없을 때")]
        [SerializeField] private string unavailableLine = "새로 안 되나 보네요. 그냥 갈게요.";

        public Vector2 VisitWindow => visitWindow;
        public float PatienceSeconds => patienceSeconds;
        public float LineSeconds => lineSeconds;
        public float RepeatSeconds => repeatSeconds;
        public Sprite Icon => icon;
        public ItemData LargeBucket => largeBucket;
        public ItemData RegularBucket => regularBucket;
        public ItemData Corn => corn;
        public ItemData Popcorn(BucketSize size) => size == BucketSize.Large ? largePopcorn : regularPopcorn;
        public string Prompt => prompt;
        public string LargeLine => largeLine;
        public string RegularLine => regularLine;
        public string ThanksLine => thanksLine;
        public string GiveUpLine => giveUpLine;
        public string UnavailableLine => unavailableLine;
    }
}
