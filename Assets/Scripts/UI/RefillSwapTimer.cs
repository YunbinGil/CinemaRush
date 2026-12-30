using CinemaRush.Kitchen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 통을 갈아 끼우는 동안 그 자리에 남은 시간을 링과 초로 띄운다. 모양은 씬에 두고 여기서는 값과 위치만 바꾼다.
    /// </summary>
    public class RefillSwapTimer : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private RefillSlot[] slots;
        [Tooltip("보이기·숨기기와 위치 이동을 할 루트. 이 컴포넌트가 붙은 오브젝트가 아니어야 계속 Update가 돈다")]
        [SerializeField] private RectTransform content;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text timeText;
        [Tooltip("통 바닥에서 이만큼(m) 위에 띄운다")]
        [SerializeField] private float height = 0.45f;
        [Tooltip("이 거리(m) 안에서만 보인다")]
        [SerializeField] private float maxDistance = 4f;

        private int shownSeconds = -1;

        private void Awake() => content.gameObject.SetActive(false);

        private void LateUpdate()
        {
            RefillSlot active = null;
            foreach (var slot in slots)
                if (slot.Swapping) { active = slot; break; }

            Vector3 screen = default;
            bool visible = active != null
                && (active.transform.position - viewCamera.transform.position).sqrMagnitude < maxDistance * maxDistance;
            if (visible)
            {
                screen = viewCamera.WorldToScreenPoint(active.transform.position + Vector3.up * height);
                visible = screen.z > 0f;
            }
            if (content.gameObject.activeSelf != visible) content.gameObject.SetActive(visible);
            if (!visible) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)content.parent, screen, null, out Vector2 local);
            content.localPosition = local;
            fill.fillAmount = active.SwapRemaining;
            int seconds = Mathf.CeilToInt(active.SwapLeft);
            if (seconds == shownSeconds) return;
            shownSeconds = seconds;
            timeText.text = $"{seconds}s";
        }
    }
}
