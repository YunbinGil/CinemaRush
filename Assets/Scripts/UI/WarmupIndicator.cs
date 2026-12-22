using CinemaRush.Kitchen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 머신 위의 예열 로딩 링(월드 캔버스). 예열하는 동안에만 보이고 카메라를 마주 본다.
    /// 오브젝트·스타일은 머신 프리팹에 두고 여기서는 값만 갱신한다.
    /// </summary>
    public class WarmupIndicator : MonoBehaviour
    {
        [SerializeField] private MachineReadyState state;
        [SerializeField] private GameObject content;
        [Tooltip("Image Type: Filled / Radial 360")]
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;

        private Camera viewCamera;
        private int shownSeconds = -1;

        private void OnEnable()
        {
            state.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => state.Changed -= Refresh;

        private void Refresh()
        {
            shownSeconds = -1;
            content.SetActive(state.IsWarmingUp);
        }

        private void LateUpdate()
        {
            if (!state.IsWarmingUp) return;

            fill.fillAmount = state.WarmupProgress;
            int seconds = Mathf.CeilToInt(state.WarmupRemaining);
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                label.text = $"{state.WarmupLabel}\n{seconds}s";
            }

            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null) transform.rotation = Quaternion.LookRotation(viewCamera.transform.forward);
        }
    }
}
