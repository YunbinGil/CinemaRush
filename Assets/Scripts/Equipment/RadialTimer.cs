using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 설비 하나의 타이머를 로딩 링 모양으로 보여 준다(흰 링 위에 회색 부채꼴, 가운데 남은 초).
    /// 설비의 표시 값이 바뀔 때(초 단위)만 갱신하므로 매 프레임 문자열을 만들지 않는다.
    /// 설비 머신 위의 월드 링과 [F1] 현황판의 행이 같은 컴포넌트를 쓴다.
    /// </summary>
    public class RadialTimer : MonoBehaviour
    {
        [Tooltip("남은 비율만큼 채워지는 링(Image Type: Filled / Radial 360)")]
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text timeText;
        [Tooltip("설비 이름. 비워 두면 표시하지 않는다")]
        [SerializeField] private TMP_Text nameText;
        [Tooltip("상태 문구. 비워 두면 표시하지 않는다")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Color normalColor = new Color(0.78f, 0.78f, 0.78f);
        [SerializeField] private Color warningColor = new Color(1f, 0.25f, 0.2f);

        private Equipment equipment;

        /// <summary>설비를 연결하고 현재 값을 한 번 그린다. null이면 연결을 끊는다.</summary>
        public void Bind(Equipment target)
        {
            if (equipment != null) equipment.DisplayChanged -= OnDisplayChanged;
            equipment = target;
            if (equipment == null) return;

            equipment.DisplayChanged += OnDisplayChanged;
            if (nameText != null) nameText.text = equipment.DisplayName;
            OnDisplayChanged(equipment);
        }

        private void OnDestroy()
        {
            if (equipment != null) equipment.DisplayChanged -= OnDisplayChanged;
        }

        private void OnDisplayChanged(Equipment source)
        {
            int seconds = source.TimerSeconds;
            if (fill != null)
            {
                fill.fillAmount = source.TimerFill;
                fill.color = source.TimerWarning ? warningColor : normalColor;
            }
            if (timeText != null) timeText.text = seconds >= 0 ? $"{seconds}s" : string.Empty;
            if (statusText != null) statusText.text = source.StatusText;
        }
    }
}
