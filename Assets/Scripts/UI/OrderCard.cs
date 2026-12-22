using System;
using CinemaRush.Orders;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>주문 모니터의 주문 카드 한 칸. 내역이 칸을 넘으면 펼치기 버튼으로 아래로 늘인다.</summary>
    public class OrderCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text linesText;
        [SerializeField] private GameObject selectedFrame;
        [Tooltip("상태 글자 뒤의 배지. 대기 중에는 숨긴다")]
        [SerializeField] private GameObject stateChip;

        [Header("인내심")]
        [Tooltip("남은 인내심 막대. 호출한 뒤에는 숨긴다")]
        [SerializeField] private GaugeBar patience;

        [Header("상태별 배경색")]
        [SerializeField] private Image background;
        [SerializeField] private Color waitingColor = Color.white;
        [SerializeField] private Color acceptedColor = Color.white;
        [SerializeField] private Color calledColor = Color.white;

        [Header("상태 글자색")]
        [SerializeField] private Color acceptedTextColor = Color.black;
        [SerializeField] private Color calledTextColor = Color.black;

        [Header("펼치기")]
        [SerializeField] private LayoutElement layout;
        [SerializeField] private Button expandButton;
        [SerializeField] private TMP_Text expandLabel;
        [SerializeField, Min(0f)] private float collapsedHeight = 272f;

        private bool expanded;
        private float linesHeight;

        public Order Order { get; private set; }
        public event Action<OrderCard> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(this));
            expandButton.onClick.AddListener(() =>
            {
                expanded = !expanded;
                Resize();
            });
        }

        // 남은 시간은 이벤트 없이 줄어든다. 값이 같으면 막대는 다시 그리지 않는다.
        private void Update()
        {
            if (Order != null) patience.Show(Order.Remaining / Order.Patience);
        }

        public void Show(Order order, bool selected)
        {
            gameObject.SetActive(true);
            selectedFrame.SetActive(selected);
            patience.gameObject.SetActive(order.State != OrderState.Called);
            patience.Show(order.Remaining / order.Patience);

            if (Order != order)
            {
                Order = order;
                numberText.text = $"주문 #{order.Number}";
                linesText.text = OrderText.Lines(order);
                linesHeight = linesText.GetPreferredValues(linesText.text).y;
                expanded = false;
                Resize();
            }
            background.color = order.State switch
            {
                OrderState.Accepted => acceptedColor,
                OrderState.Called => calledColor,
                _ => waitingColor,
            };
            stateChip.SetActive(order.State != OrderState.Waiting);
            stateText.color = order.State == OrderState.Called ? calledTextColor : acceptedTextColor;
            stateText.text = order.State switch
            {
                OrderState.Accepted => "접수됨",
                OrderState.Called => "호출됨",
                _ => "",
            };
        }

        // 글자 크기는 그대로 두고 칸 높이를 바꾼다. 내역 영역의 위·아래 여백은 씬에서 정한 값을 쓴다.
        private void Resize()
        {
            RectTransform lines = linesText.rectTransform;
            float top = -lines.offsetMax.y;
            float margin = lines.offsetMin.x * 0.5f;
            bool overflows = top + linesHeight + margin > collapsedHeight;
            float bottom = overflows ? ((RectTransform)expandButton.transform).rect.height + margin : margin;

            expandButton.gameObject.SetActive(overflows);
            expandLabel.text = expanded ? "▲ 접기" : "▼ 펼치기";
            lines.offsetMin = new Vector2(lines.offsetMin.x, bottom);
            layout.preferredHeight = overflows && expanded ? top + linesHeight + bottom : collapsedHeight;
        }

        public void Hide()
        {
            Order = null;
            gameObject.SetActive(false);
        }
    }
}
