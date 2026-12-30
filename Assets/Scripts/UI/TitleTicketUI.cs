using UnityEngine;
using UnityEngine.EventSystems;

namespace CinemaRush.UI
{
    /// <summary>타이틀의 티켓 한 장. 처음에 창구 아래에서 솟아오르고, 가리키면 뽑혀 올라온다.</summary>
    public class TitleTicketUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("움직이는 부분. 가리키기 판정은 움직이지 않는 이 오브젝트가 받는다")]
        [SerializeField] private RectTransform body;
        [SerializeField, Min(0f)] private float delay;
        [SerializeField] private float introDrop = 420f;
        [SerializeField, Min(0.01f)] private float introSeconds = 0.45f;
        [SerializeField] private float hoverLift = 28f;
        [SerializeField] private float hoverTilt = 3f;

        private float introTime;
        private float hover;
        private bool hovered;

        private void OnEnable()
        {
            introTime = -delay;
            hover = 0f;
            hovered = false;
            Place();
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;

        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        private void Update()
        {
            float step = Time.unscaledDeltaTime;
            introTime += step;
            hover = Mathf.MoveTowards(hover, hovered ? 1f : 0f, 8f * step);
            Place();
        }

        private void Place()
        {
            // 끝에서 살짝 넘었다가 돌아오는 곡선.
            float t = Mathf.Clamp01(introTime / introSeconds) - 1f;
            float eased = 1f + t * t * (2.7f * t + 1.7f);
            body.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-introDrop, 0f, eased) + hover * hoverLift);
            body.localEulerAngles = new Vector3(0f, 0f, hover * hoverTilt);
        }
    }
}
