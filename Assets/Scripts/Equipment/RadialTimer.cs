using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.Kitchen
{
    /// <summary>
    /// 설비 하나의 타이머를 로딩 링 모양으로 보여 준다(흰 링 위에 회색 부채꼴, 가운데에 만들어지는 음식 그림과 작은 남은 초. 그림이 없으면 남은 초만 크게).
    /// 설비의 표시 값이 바뀔 때(초 단위)만 갱신하므로 매 프레임 문자열을 만들지 않는다.
    /// 설비 머신 위의 월드 링과 [F3] 현황판의 행이 같은 컴포넌트를 쓴다.
    /// </summary>
    public class RadialTimer : MonoBehaviour
    {
        [Tooltip("남은 비율만큼 채워지는 링(Image Type: Filled / Radial 360)")]
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text timeText;
        [Tooltip("링 가운데의 음식 그림. 비워 두면 그림 없이 초만 표시한다")]
        [SerializeField] private Image icon;
        [Tooltip("그림이 있을 때 초를 작게 띄우는 글자")]
        [SerializeField] private TMP_Text smallTimeText;
        [Tooltip("설비 이름. 비워 두면 표시하지 않는다")]
        [SerializeField] private TMP_Text nameText;
        [Tooltip("상태 문구. 비워 두면 표시하지 않는다")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Color normalColor = new Color(0.78f, 0.78f, 0.78f);
        [SerializeField] private Color warningColor = new Color(1f, 0.25f, 0.2f);

        private Equipment equipment;
        private MachineReadyState power;   // 전원이 있는 머신이면 예열 상태를 함께 보여 준다
        private int shownWarmup = -1;

        /// <summary>설비를 연결하고 현재 값을 한 번 그린다. null이면 연결을 끊는다.</summary>
        public void Bind(Equipment target)
        {
            Unbind();
            equipment = target;
            if (equipment == null) return;

            equipment.DisplayChanged += OnDisplayChanged;
            power = equipment.GetComponentInParent<MachineReadyState>();
            if (power != null) power.Changed += OnPowerChanged;
            if (nameText != null) nameText.text = equipment.DisplayName;
            OnDisplayChanged(equipment);
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (equipment != null) equipment.DisplayChanged -= OnDisplayChanged;
            if (power != null) power.Changed -= OnPowerChanged;
            power = null;
            shownWarmup = -1;
        }

        private void OnPowerChanged()
        {
            shownWarmup = -1;
            if (equipment != null) OnDisplayChanged(equipment);
        }

        // 예열 남은 초는 설비가 알려 주지 않으므로, 초가 바뀔 때만 다시 그린다.
        private void Update()
        {
            if (power != null && power.IsWarmingUp && Mathf.CeilToInt(power.WarmupRemaining) != shownWarmup)
                OnDisplayChanged(equipment);
        }

        private void OnDisplayChanged(Equipment source)
        {
            bool warming = power != null && power.IsWarmingUp;
            int seconds = warming ? Mathf.CeilToInt(power.WarmupRemaining) : source.TimerSeconds;
            if (warming) shownWarmup = seconds;
            if (fill != null)
            {
                // 링은 남은 비율을 보여 준다(조리 타이머와 같은 방향).
                fill.fillAmount = warming ? 1f - power.WarmupProgress : source.TimerFill;
                fill.color = !warming && source.TimerWarning ? warningColor : normalColor;
            }
            Sprite sprite = warming || icon == null ? null : source.ResultIcon;
            if (icon != null)
            {
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
            string time = seconds >= 0 ? $"{seconds}s" : string.Empty;
            bool small = sprite != null && smallTimeText != null;
            if (timeText != null) timeText.text = small ? string.Empty : time;
            if (smallTimeText != null) smallTimeText.text = small ? time : string.Empty;
            if (statusText != null) statusText.text = warming ? power.WarmupLabel : source.StatusText;
        }
    }
}
