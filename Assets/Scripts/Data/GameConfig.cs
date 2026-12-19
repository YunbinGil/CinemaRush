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

        public int OpenHour => openHour;
        public int CloseHour => closeHour;
        public float SecondsPerGameHour => secondsPerGameHour;
        public int CampaignDays => campaignDays;
        public int StartingMoney => startingMoney;
        public int TargetRevenue => targetRevenue;
        public float TargetStars => targetStars;

        private void OnValidate()
        {
            if (closeHour <= openHour)
                closeHour = Mathf.Min(24, openHour + 1);
        }
    }
}
