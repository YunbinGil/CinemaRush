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
        [Tooltip("벽이나 설비에 파묻히지 않게 카메라 쪽으로 당기는 거리(m)")]
        [SerializeField, Min(0f)] private float towardCamera = 0.35f;
        [Tooltip("커지며 나타나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float popSeconds = 0.12f;

        private Camera viewCamera;
        private Vector3 fullScale;
        private float shown;
        private float left;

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
            transform.localScale = fullScale * Mathf.SmoothStep(0f, 1f, shown / popSeconds);
            Vector3 position = head.position + Vector3.up * height;
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null)
            {
                position = Vector3.MoveTowards(position, viewCamera.transform.position, towardCamera);
                transform.rotation = viewCamera.transform.rotation;
            }
            transform.position = position;
        }
    }
}
