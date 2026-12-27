using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>지금 해야 할 일 카드 한 장. 왼쪽에서 밀려 들어오고, 끝나면 접히며 빠진다.</summary>
    public class TaskCardUI : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text roomText;
        [SerializeField] private TMP_Text taskText;
        [SerializeField] private TMP_Text timeText;
        [Tooltip("남은 시간만큼 줄어드는 막대. 오른쪽 앵커를 옮긴다")]
        [SerializeField] private RectTransform bar;
        [SerializeField] private Image barImage;
        [Tooltip("옆으로 밀리는 부분")]
        [SerializeField] private RectTransform body;
        [SerializeField] private CanvasGroup group;
        [Tooltip("아래 카드와 상영표를 부드럽게 밀어내는 높이")]
        [SerializeField] private LayoutElement layout;
        [SerializeField, Min(1f)] private float height = 62f;
        [SerializeField, Min(0.01f)] private float slideSeconds = 0.25f;
        [SerializeField] private float slideDistance = 120f;

        [Header("급할 때")]
        [Tooltip("남은 시간이 이 초 이하면 색이 바뀌고 숫자가 뛴다")]
        [SerializeField, Min(0f)] private float urgentSeconds = 10f;
        [SerializeField] private Color normalColor = new Color(1f, 0.82f, 0.05f);
        [SerializeField] private Color urgentColor = new Color(1f, 0.42f, 0.35f);

        private bool open;
        private float shown;
        private int seconds = -1;

        /// <summary>쓰고 있지 않아 새 일을 받을 수 있는지. 빠지는 중이면 false.</summary>
        public bool IsFree => !gameObject.activeSelf;

        public void Open()
        {
            open = true;
            shown = 0f;
            seconds = -1;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Slide();
        }

        public void Close() => open = false;

        public void SetTask(Sprite sprite, string room, string task)
        {
            icon.sprite = sprite;
            roomText.text = room;
            taskText.text = task;
        }

        public void SetTime(float left, float total)
        {
            float ratio = total > 0f ? Mathf.Clamp01(left / total) : 0f;
            bar.anchorMax = new Vector2(ratio, bar.anchorMax.y);

            bool urgent = left <= urgentSeconds;
            float beat = urgent ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(left * Mathf.PI)) : 1f;
            timeText.rectTransform.localScale = new Vector3(beat, beat, 1f);

            int next = Mathf.CeilToInt(Mathf.Max(0f, left));
            if (next == seconds) return;
            seconds = next;
            timeText.text = $"{next / 60}:{next % 60:00}";
            timeText.color = barImage.color = urgent ? urgentColor : normalColor;
        }

        private void Update()
        {
            float target = open ? 1f : 0f;
            if (Mathf.Approximately(shown, target))
            {
                if (!open) gameObject.SetActive(false);
                return;
            }
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime / slideSeconds);
            Slide();
        }

        private void Slide()
        {
            float amount = Mathf.SmoothStep(0f, 1f, shown);
            layout.preferredHeight = height * amount;
            body.anchoredPosition = new Vector2(-slideDistance * (1f - amount), 0f);
            group.alpha = amount;
        }
    }
}
