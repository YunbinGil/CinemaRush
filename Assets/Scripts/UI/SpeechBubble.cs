using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 손님 머리 위에 대사를 잠깐 띄우는 말풍선(월드 캔버스). 머리를 따라다니며 카메라를 마주 본다.
    /// 오브젝트·스타일은 프리팹에 두고 여기서는 내용과 표시만 바꾼다.
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [Tooltip("따라다닐 머리 뼈. 눕거나 쓰러져도 머리 위에 뜬다")]
        [SerializeField] private Transform head;
        [Tooltip("머리 뼈에서 말풍선 아래 끝까지의 높이(m)")]
        [SerializeField, Min(0f)] private float height = 0.4f;
        [Tooltip("머리 뼈에서 정수리까지(m). 가까워져도 이만큼은 낮추지 않아 머리를 가리지 않는다")]
        [SerializeField, Min(0f)] private float headTop = 0.25f;
        [Tooltip("벽이나 설비에 파묻히지 않게 카메라 쪽으로 당기는 거리(m)")]
        [SerializeField, Min(0f)] private float towardCamera = 0.35f;
        [Tooltip("커지며 나타나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float popSeconds = 0.12f;
        [Tooltip("카메라가 이 거리(m)보다 가까우면 말풍선을 줄이고 낮춰서 화면 밖으로 잘리지 않게 한다")]
        [SerializeField, Min(0.1f)] private float fullSizeDistance = 3.2f;
        [Tooltip("말풍선 위 끝이 넘지 않는 화면 높이(0 아래, 1 위). 위쪽 HUD에 가리지 않게 낮추고 모자라면 줄인다")]
        [SerializeField, Range(0.5f, 1f)] private float screenTop = 0.79f;
        [Tooltip("화면 위에 맞추느라 줄일 때의 가장 작은 비율")]
        [SerializeField, Range(0.3f, 1f)] private float minShrink = 0.65f;

        private Camera viewCamera;
        private Vector3 fullScale;
        private float shown;
        private float left;
        private readonly Vector3[] corners = new Vector3[4];

        public void Say(string line, float seconds)
        {
            if (fullScale == Vector3.zero) fullScale = transform.localScale;
            label.text = line;
            left = seconds;
            shown = 0f;
            transform.localScale = Vector3.zero;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        private void LateUpdate()
        {
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                Hide();
                return;
            }

            shown += Time.deltaTime;
            if (viewCamera == null) viewCamera = Camera.main;
            float near = viewCamera == null ? 1f
                : Mathf.Clamp(Vector3.Distance(viewCamera.transform.position, head.position) / fullSizeDistance, 0.35f, 1f);
            transform.localScale = fullScale * (near * Mathf.SmoothStep(0f, 1f, shown / popSeconds));
            float clearance = Mathf.Min(headTop, height);
            Vector3 position = head.position + Vector3.up * (clearance + (height - clearance) * near);
            if (viewCamera != null)
            {
                position = Vector3.MoveTowards(position, viewCamera.transform.position, towardCamera);
                transform.rotation = viewCamera.transform.rotation;
            }
            transform.position = position;
            if (viewCamera != null) KeepBelowTop((height - clearance) * near);
        }

        // 머리를 가리지 않는 만큼(maxDrop) 먼저 낮추고, 그래도 넘으면 남은 만큼 줄인다.
        private void KeepBelowTop(float maxDrop)
        {
            ((RectTransform)transform).GetWorldCorners(corners);
            Vector3 top = viewCamera.WorldToViewportPoint(corners[1]);
            if (top.z <= 0f || top.y <= screenTop) return;

            float perViewport = 2f * top.z * Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float excess = (top.y - screenTop) * perViewport;
            float drop = Mathf.Min(excess, maxDrop);
            transform.position -= viewCamera.transform.up * drop;

            float tall = Vector3.Distance(corners[0], corners[1]);
            if (excess > drop && tall > 0f) transform.localScale *= Mathf.Max(minShrink, 1f - (excess - drop) / tall);
        }
    }
}
