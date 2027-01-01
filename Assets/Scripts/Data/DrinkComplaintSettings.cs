using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>음료 맛이 이상하다는 손님과 통 교체의 시간·대사. 확률과 평점은 <see cref="BalanceTable"/>에 있다.</summary>
    [CreateAssetMenu(menuName = "CinemaRush/Drink Complaint Settings")]
    public class DrinkComplaintSettings : ScriptableObject
    {
        [Tooltip("상영이 시작하고 손님이 오기까지의 게임 분 범위")]
        [SerializeField] private Vector2 visitWindow = new Vector2(5f, 40f);
        [Tooltip("맨 앞에 선 손님이 기다리는 시간(실제 초). 창고에 다녀와 교체할 시간이 있어야 한다")]
        [SerializeField, Min(10f)] private float patienceSeconds = 150f;
        [Tooltip("통 하나를 갈아 끼우는 시간(초)")]
        [SerializeField, Min(0.1f)] private float swapSeconds = 8f;
        [SerializeField, Min(1f)] private float lineSeconds = 5f;
        [Tooltip("같은 말을 다시 하는 간격(초)")]
        [SerializeField, Min(2f)] private float repeatSeconds = 12f;
        [Tooltip("손님 머리 위 말풍선의 그림")]
        [SerializeField] private Sprite icon;
        [Tooltip("손님이 들고 오고, 교체 뒤에 새로 건넬 음료")]
        [SerializeField] private ItemData soda;
        [Tooltip("새 탄산 컵을 만드는 데 드는 빈 컵과 뚜껑")]
        [SerializeField] private ItemData cup;
        [SerializeField] private ItemData lid;
        [Tooltip("갈아 끼우는 시럽 상자·탄산통(종류 순)")]
        [SerializeField] private ItemData[] units;

        [Header("손님 대사(시럽·탄산통 종류 순)")]
        [SerializeField] private string[] complaintLines =
        {
            "콜라가 밍밍해요.", "사이다가 밍밍해요.", "제로콜라가 밍밍해요.",
            "판판다 오렌지가 밍밍해요.", "웰니스 포도가 밍밍해요.", "음료에 김이 다 빠졌어요.",
        };
        [SerializeField] private string prompt = "새 탄산 컵 건네기";
        [SerializeField] private string thanksLine = "감사합니다!";
        [SerializeField] private string giveUpLine = "됐어요. 그냥 갈게요.";
        [Tooltip("재고가 떨어져 해결할 수 없을 때")]
        [SerializeField] private string unavailableLine = "안 되나 보네요. 그냥 갈게요.";

        [Header("교체 자리 안내")]
        [SerializeField] private string swapPrompt = "통 교체";
        [SerializeField] private string swappingText = "교체 중";
        [SerializeField] private string wrongUnitText = "여기에 맞는 통이 아닙니다.";

        public Vector2 VisitWindow => visitWindow;
        public float PatienceSeconds => patienceSeconds;
        public float SwapSeconds => swapSeconds;
        public float LineSeconds => lineSeconds;
        public float RepeatSeconds => repeatSeconds;
        public Sprite Icon => icon;
        public ItemData Soda => soda;
        public ItemData Cup => cup;
        public ItemData Lid => lid;
        public ItemData Unit(RefillType type) => units[(int)type];
        public string ComplaintLine(RefillType type) => complaintLines[(int)type];
        public string Prompt => prompt;
        public string ThanksLine => thanksLine;
        public string GiveUpLine => giveUpLine;
        public string UnavailableLine => unavailableLine;
        public string SwapPrompt => swapPrompt;
        public string SwappingText => swappingText;
        public string WrongUnitText => wrongUnitText;
    }
}
