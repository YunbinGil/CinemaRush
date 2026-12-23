using CinemaRush.Kitchen;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.UI
{
    /// <summary>
    /// 기본 조작 안내 패널을 [H]로 펼치고 접는다. 처음에는 펼쳐져 있다.
    /// 안내 내용과 모양은 씬에 두고 여기서는 표시 여부만 바꾼다.
    /// </summary>
    public class ControlsGuideUI : MonoBehaviour
    {
        [SerializeField] private GameObject expanded;
        [Tooltip("접었을 때 대신 보이는 작은 [H] 안내")]
        [SerializeField] private GameObject collapsed;

        private void Awake() => SetExpanded(true);

        private void Update()
        {
            var keyboard = Keyboard.current;
            // 모니터 확대 중에는 HUD가 꺼져 있으므로 보이지 않는 채로 바뀌지 않게 한다.
            if (keyboard != null && keyboard.hKey.wasPressedThisFrame && !MonitorZoomView.IsOpen)
                SetExpanded(!expanded.activeSelf);
        }

        private void SetExpanded(bool open)
        {
            expanded.SetActive(open);
            collapsed.SetActive(!open);
        }
    }
}
