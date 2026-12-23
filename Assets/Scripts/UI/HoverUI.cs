using CinemaRush.Kitchen;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 조준 중인 대상의 조작 키와 기능 설명을 표시한다.
    /// 반투명 배경 위에 글자를 두고, 대상이 화면에 보이는 위치를 따라 움직인다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HoverUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text keyText;
        [SerializeField] private TMP_Text descriptionText;
        [Tooltip("조준한 음식의 남은 신선도")]
        [SerializeField] private FreshnessPips freshness;

        [Header("위치")]
        [Tooltip("대상 기준점에서 화면상으로 얼마나 띄울지(캔버스 단위). 패널은 기준점 위쪽에 놓인다")]
        [SerializeField] private Vector2 screenOffset = new Vector2(0f, 24f);
        [Tooltip("대상이 바뀐 직후 새 위치로 미끄러지는 속도. 클수록 빠르다")]
        [SerializeField, Min(0.1f)] private float followSharpness = 25f;
        [Tooltip("대상이 바뀐 뒤 미끄러지며 이동하는 시간(초)")]
        [SerializeField, Min(0f)] private float slideDuration = 0.12f;
        [Tooltip("화면 가장자리에서 띄울 여백")]
        [SerializeField, Min(0f)] private float edgeMargin = 20f;

        private CanvasGroup group;
        private RectTransform rect;
        private RectTransform canvasRect;
        private bool visible;
        private bool snapNext;
        private float slideUntil;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvasRect = (RectTransform)canvas.rootCanvas.transform;
            Hide();
        }

        public void Show(string keyHint, string description)
        {
            // 키가 여러 개면 줄마다 괄호를 두르고 오른쪽을 맞춘다(설명의 같은 줄과 짝을 이룬다).
            if (keyText != null) keyText.text = $"<align=right>[{keyHint.Replace("\n", "]\n[")}]";
            if (descriptionText != null) descriptionText.text = "<align=left>" + description;

            if (!visible) snapNext = true;   // 처음 나타날 때는 이전 위치에서 미끄러지지 않고 바로 놓는다.
            else slideUntil = Time.unscaledTime + slideDuration;   // 대상이 바뀌어 다시 Show 된 경우
            visible = true;
            group.alpha = 1f;
        }

        /// <summary>조준한 대상에 든 음식. 없으면 null.</summary>
        public void SetFood(Perishable food)
        {
            if (freshness != null) freshness.SetFood(food);
        }

        public void Hide()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            visible = false;
            group.alpha = 0f;
        }

        /// <summary>월드 좌표 <paramref name="worldPoint"/>가 화면에 보이는 위치 위쪽으로 패널을 옮긴다.</summary>
        public void Follow(Camera cam, Vector3 worldPoint)
        {
            if (!visible || canvasRect == null) return;

            Vector3 screen = cam.WorldToScreenPoint(worldPoint);
            // 카메라 뒤쪽이면 의미 없는 좌표이므로 화면 중앙에 둔다.
            if (screen.z <= 0f) screen = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);

            // 이 캔버스는 Screen Space Overlay 이므로 카메라 인자는 null.
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            Vector2 target = ClampToCanvas(local + screenOffset);

            // 패널·캔버스 중심이 다르면 anchoredPosition 과 어긋나므로 앵커가 중앙(0.5, 0.5)이라고 가정한다.
            // 같은 대상을 따라갈 때는 보간 없이 바로 놓는다(보간하면 움직일 때 뒤처져 흔들려 보인다).
            // 대상이 바뀐 직후 짧은 시간만 미끄러지듯 이동한다.
            bool slide = !snapNext && Time.unscaledTime < slideUntil;
            rect.anchoredPosition = slide
                ? Vector2.Lerp(rect.anchoredPosition, target, 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime))
                : target;
            snapNext = false;
        }

        private Vector2 ClampToCanvas(Vector2 position)
        {
            Rect canvas = canvasRect.rect;
            Vector2 size = rect.rect.size;
            Vector2 pivot = rect.pivot;

            float minX = canvas.xMin + edgeMargin + size.x * pivot.x;
            float maxX = canvas.xMax - edgeMargin - size.x * (1f - pivot.x);
            float minY = canvas.yMin + edgeMargin + size.y * pivot.y;
            float maxY = canvas.yMax - edgeMargin - size.y * (1f - pivot.y);

            position.x = Mathf.Clamp(position.x, minX, Mathf.Max(minX, maxX));
            position.y = Mathf.Clamp(position.y, minY, Mathf.Max(minY, maxY));
            return position;
        }
    }
}
