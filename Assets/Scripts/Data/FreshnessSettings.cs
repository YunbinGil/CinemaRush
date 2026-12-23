using UnityEngine;

namespace CinemaRush.Data
{
    /// <summary>
    /// 남은 신선도를 불 아이콘 몇 개로 보여 줄지 정한다.
    /// 제한 시간이 다른 음식에도 맞도록 초가 아니라 남은 비율로 둔다.
    /// </summary>
    [CreateAssetMenu(fileName = "FreshnessSettings", menuName = "CinemaRush/Freshness Settings")]
    public class FreshnessSettings : ScriptableObject
    {
        [Tooltip("남은 비율이 이 값 이상이면 불 3개")]
        [SerializeField, Range(0f, 1f)] private float threePipRatio = 0.5f;
        [Tooltip("남은 비율이 이 값 이상이면 불 2개, 그 아래는 1개")]
        [SerializeField, Range(0f, 1f)] private float twoPipRatio = 1f / 6f;

        /// <summary>남은 시간은 올림한 초로 비교한다. 다 지나면 0.</summary>
        public int PipsFor(float remaining, float shelfLife)
        {
            if (remaining <= 0f || shelfLife <= 0f) return 0;

            // 비율 곱셈의 오차로 경계 초가 아래 단계로 떨어지지 않게 조금 여유를 둔다.
            float seconds = Mathf.Ceil(remaining) + 0.001f;
            return seconds >= shelfLife * threePipRatio ? 3 : seconds >= shelfLife * twoPipRatio ? 2 : 1;
        }
    }
}
