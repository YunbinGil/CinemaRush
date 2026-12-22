using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 남은 양을 막대 폭으로 보여 준다. 채움 이미지를 잘라 내지 않고 폭을 줄이므로 끝 모양이 유지된다.
    /// </summary>
    public class GaugeBar : MonoBehaviour
    {
        [Tooltip("왼쪽에 고정되어 폭이 줄어드는 채움 부분")]
        [SerializeField] private RectTransform fill;

        private float shown = -1f;

        /// <param name="ratio">0~1.</param>
        public void Show(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (ratio == shown) return;
            shown = ratio;
            fill.anchorMax = new Vector2(ratio, fill.anchorMax.y);
        }
    }
}
