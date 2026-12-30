using CinemaRush.Core;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 꽂이에 꽂힌 출근 카드 한 장(저장 슬롯 하나). 열릴 때 차례로 솟아오르고, 가리키면 살짝 뽑힌다.
    /// 시간이 멈춘 설정 창에서 쓰므로 unscaled 시간으로 움직인다.
    /// </summary>
    public class SaveCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("움직이는 부분. 가리키기 판정은 움직이지 않는 이 오브젝트가 받는다")]
        [SerializeField] private RectTransform body;
        [SerializeField] private Button saveButton;
        [SerializeField] private TMP_Text saveText;
        [SerializeField] private Button loadButton;
        [SerializeField] private TMP_Text loadText;

        [SerializeField] private GameObject filled;
        [SerializeField] private GameObject empty;
        [Tooltip("지금 쓰는 슬롯에 찍는 도장")]
        [SerializeField] private RectTransform currentStamp;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nicknameText;
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text starsText;
        [SerializeField] private TMP_Text dateText;

        [Header("움직임")]
        [SerializeField] private float introDrop = 260f;
        [SerializeField] private float introSeconds = 0.35f;
        [SerializeField] private float hoverLift = 18f;
        [SerializeField] private float punchSeconds = 0.3f;

        private float introTime;
        private float punchTime;
        private float lift;
        private bool hovered;
        private string saveLabel;
        private string loadLabel;

        public Button SaveButton => saveButton;
        public Button LoadButton => loadButton;

        private void Awake()
        {
            saveLabel = saveText.text;
            loadLabel = loadText.text;
        }

        /// <summary>data가 null이면 빈 카드.</summary>
        public void Show(SaveData data, PlayerCharacterSet characters, bool current, bool canSave)
        {
            bool exists = data != null;
            filled.SetActive(exists);
            empty.SetActive(!exists);
            currentStamp.gameObject.SetActive(current);
            saveButton.gameObject.SetActive(canSave);
            loadButton.gameObject.SetActive(exists);
            if (!exists) return;

            bool named = !string.IsNullOrEmpty(data.nickname);
            portrait.enabled = named;
            if (named) portrait.sprite = characters.At(data.character).portrait;
            nicknameText.text = named ? data.nickname : "이름 없음";
            dayText.SetText("{0}일차", data.day);
            balanceText.text = $"{data.economy.balance:N0}원";
            starsText.SetText("{0:1}", data.stars);
            dateText.text = data.savedAt;
        }

        /// <summary>두 번 눌러야 하는 버튼의 글자를 되돌린다.</summary>
        public void Disarm()
        {
            saveText.text = saveLabel;
            loadText.text = loadLabel;
        }

        public void ArmSave() => saveText.text = "덮어쓰기";

        public void ArmLoad() => loadText.text = "한 번 더";

        /// <summary>delay초 뒤에 꽂이 아래에서 솟아오른다.</summary>
        public void PlayIntro(float delay)
        {
            introTime = -delay;
            punchTime = punchSeconds;
            lift = 0f;
            hovered = false;
            Place();
        }

        /// <summary>저장한 카드가 툭 찍힌다.</summary>
        public void Punch() => punchTime = 0f;

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;

        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        private void Update()
        {
            float step = Time.unscaledDeltaTime;
            introTime += step;
            punchTime += step;
            lift = Mathf.MoveTowards(lift, hovered ? hoverLift : 0f, hoverLift * 8f * step);
            Place();
        }

        private void Place()
        {
            // 끝에서 살짝 넘었다가 돌아오는 곡선.
            float t = Mathf.Clamp01(introTime / introSeconds) - 1f;
            float eased = 1f + t * t * (2.7f * t + 1.7f);
            body.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-introDrop, 0f, eased) + lift);

            float punch = 1f - Mathf.Clamp01(punchTime / punchSeconds);
            body.localScale = Vector3.one * (1f + 0.08f * punch);
            currentStamp.localScale = Vector3.one * (1f + 0.6f * punch);
        }
    }
}
