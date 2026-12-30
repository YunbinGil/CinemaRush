using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 캠페인 전반의 설정값. 모든 수치는 에셋에서 조정한다(코드에 하드코딩 금지).
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "CinemaRush/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("하루 길이")]
        [SerializeField, Range(0, 23)] private int openHour = 9;
        [SerializeField, Range(1, 24)] private int closeHour = 22;
        [Tooltip("게임 시간 1시간이 현실 몇 초인지")]
        [SerializeField, Min(0.1f)] private float secondsPerGameHour = 60f;

        [Header("캠페인")]
        [SerializeField, Min(1)] private int campaignDays = 15;
        [SerializeField, Min(0)] private int startingMoney = 0;
        [Tooltip("임시값. 목표 매출 확정은 이슈 #36에서 한다.")]
        [SerializeField, Min(0)] private int targetRevenue = 1000000;
        [SerializeField, Range(0f, 5f)] private float targetStars = 4f;

        [Header("정산")]
        [Tooltip("정산 때 잔고에서 빠지는 하루 고정비(원). 지금은 두지 않아 0")]
        [SerializeField, Min(0)] private int dailyFixedCost;
        [Tooltip("잔고가 이 일수만큼 연속으로 마이너스이면 폐업")]
        [SerializeField, Min(1)] private int bankruptNegativeDays = 3;

        [Header("폐점")]
        [Tooltip("정산 때 평점이 이 값보다 낮으면 하루를 센다")]
        [SerializeField, Range(0f, 5f)] private float closureStars = 1f;
        [Tooltip("낮은 평점이 이 일수만큼 이어지면 폐점")]
        [SerializeField, Min(1)] private int closureDays = 3;
        [Tooltip("이 일차부터 센다. 튜토리얼 3일은 세지 않는다")]
        [SerializeField, Min(1)] private int closureStartDay = 4;

        public int OpenHour => openHour;
        public int CloseHour => closeHour;
        public float SecondsPerGameHour => secondsPerGameHour;
        public int CampaignDays => campaignDays;
        public int StartingMoney => startingMoney;
        public int TargetRevenue => targetRevenue;
        public float TargetStars => targetStars;
        public int DailyFixedCost => dailyFixedCost;
        public int BankruptNegativeDays => bankruptNegativeDays;
        public float ClosureStars => closureStars;
        public int ClosureDays => closureDays;
        public int ClosureStartDay => closureStartDay;

        private void OnValidate()
        {
            if (closeHour <= openHour)
                closeHour = Mathf.Min(24, openHour + 1);
        }
    }
}
