using System;
using System.Collections;
using CinemaRush.Core;
using CinemaRush.Customers;
using CinemaRush.Data;
using CinemaRush.Player;
using CinemaRush.Screening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 청불 검표 창. 표와 신분증을 보여 주고 입장·거절을 받는다. 열려 있는 동안 플레이어 조작을 끄고 커서를 푼다.
    /// 오브젝트·레이아웃은 씬에 두고 여기서는 값과 표시 여부만 바꾼다.
    /// </summary>
    public class AgeCheckMinigame : MonoBehaviour
    {
        [SerializeField] private AgeCheckSettings settings;
        [SerializeField] private AgeCheckPortrait portrait;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private ScreeningManager screenings;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [Tooltip("열고 닫을 루트")]
        [SerializeField] private GameObject panel;

        [Header("연출")]
        [Tooltip("열 때 손님 얼굴을 화면 가운데보다 위에 두는 정도(세로 화각에 대한 비율)")]
        [SerializeField, Range(0f, 0.45f)] private float faceAbove = 0.27f;
        [Tooltip("표와 신분증이 아래에서 올라오는 것들")]
        [SerializeField] private RectTransform[] papers;
        [SerializeField, Min(0f)] private float slideDistance = 500f;
        [SerializeField, Min(0.01f)] private float slideSeconds = 0.25f;
        [Tooltip("신분증에 찍히는 도장 자국")]
        [SerializeField] private RectTransform stampMark;
        [SerializeField] private Graphic stampRing;
        [SerializeField] private TMP_Text stampText;
        [SerializeField] private Color passColor = new Color32(0x2f, 0x7d, 0x4f, 0xff);
        [SerializeField] private Color refuseColor = new Color32(0xb8, 0x48, 0x3e, 0xff);
        [Tooltip("도장이 찍히는 데 걸리는 시간")]
        [SerializeField, Min(0.01f)] private float stampSeconds = 0.15f;
        [Tooltip("찍힌 뒤 화면을 닫기까지")]
        [SerializeField, Min(0f)] private float holdSeconds = 0.5f;

        [Header("표")]
        [Tooltip("발권 일시 줄")]
        [SerializeField] private TMP_Text issuedText;
        [SerializeField] private TMP_Text movieText;
        [SerializeField] private TMP_Text englishTitleText;
        [Tooltip("검은 띠에 적는 상영 시각")]
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text seatText;
        [Tooltip("바코드 아래 번호")]
        [SerializeField] private TMP_Text serialText;

        [Header("신분증")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text birthText;
        [Tooltip("진짜 신분증에만 있는 표식")]
        [SerializeField] private GameObject hologram;

        [Header("안내와 버튼")]
        [SerializeField] private TMP_Text ruleText;
        [SerializeField] private Button passButton;
        [SerializeField] private Button refuseButton;
        [Tooltip("잘못 골랐을 때 점장의 말을 띄우는 상자(튜토리얼)")]
        [SerializeField] private GameObject feedbackBox;
        [SerializeField] private TMP_Text feedbackText;

        private Action<bool> decided;
        private Func<bool, string> review;
        private Vector2[] paperSpots;

        /// <summary>들여보내도 되는 손님인지.</summary>
        public static bool IsValid(VisitorKind kind) => kind == VisitorKind.Legit;

        private void Awake()
        {
            paperSpots = Array.ConvertAll(papers, p => p.anchoredPosition);
            passButton.onClick.AddListener(() => Decide(true));
            refuseButton.onClick.AddListener(() => Decide(false));
            panel.SetActive(false);
        }

        /// <summary><paramref name="customer"/>의 표와 신분증을 띄운다. 고르면 <paramref name="onDecided"/>에 입장 여부를 준다.</summary>
        public void Show(ScreeningSession session, VisitorKind kind, string seat, CustomerAppearance customer,
            Action<bool> onDecided, Func<bool, string> onReview = null)
        {
            decided = onDecided;
            review = onReview;
            feedbackBox.SetActive(false);
            movieText.text = session.Movie.Title;
            int now = Mathf.FloorToInt(timeManager.GameMinutes);
            int start = Mathf.RoundToInt(timeManager.GameMinutes - session.Clock);
            int end = start + session.Movie.RunMinutes;
            issuedText.SetText("{0}일차 {1:00}:{2:00} (BOX_1)", gameManager.CurrentDay, now / 60, now % 60);
            englishTitleText.text = session.Movie.EnglishTitle;
            timeText.text = $"{start / 60:00}:{start % 60:00} ~ {end / 60:00}:{end % 60:00}";
            seatText.text = $"{screenings.NumberOf(session.Room)}관  {seat}";
            serialText.text = $"{settings.CurrentYear}-{gameManager.CurrentDay:0000}-{UnityEngine.Random.Range(1000, 10000)}";
            nameText.text = settings.NextName();
            birthText.SetText("{0}년생", settings.NextBirthYear(kind == VisitorKind.Underage));
            hologram.SetActive(kind != VisitorKind.Forged);
            ruleText.SetText("올해 {0}년 · 만 {1}세 이상 ({2}년생까지 입장)", settings.CurrentYear, settings.MinAge,
                settings.CurrentYear - settings.MinAge);
            portrait.Shoot(customer, kind == VisitorKind.Borrowed);

            stampMark.gameObject.SetActive(false);
            passButton.interactable = refuseButton.interactable = true;
            panel.SetActive(true);
            SetPlayerControl(false);
            playerController.LookToward(customer.Head.position, faceAbove);
            StopAllCoroutines();
            StartCoroutine(SlideIn());
        }

        /// <summary>고르지 않고 닫는다(손님이 그냥 들어갔거나 회차가 끝났을 때).</summary>
        public void Hide()
        {
            if (decided == null) return;
            decided = null;
            StopAllCoroutines();
            panel.SetActive(false);
            SetPlayerControl(true);
        }

        private void Decide(bool pass)
        {
            // 틀렸다고 알려 줄 것이 있으면 도장을 찍지 않고 다시 고르게 한다.
            string hint = review?.Invoke(pass);
            if (hint != null)
            {
                feedbackText.text = hint;
                feedbackBox.SetActive(true);
                return;
            }
            feedbackBox.SetActive(false);
            passButton.interactable = refuseButton.interactable = false;
            StartCoroutine(Stamp(pass));
        }

        private IEnumerator SlideIn()
        {
            for (float t = 0f; t < slideSeconds; t += Time.deltaTime)
            {
                Place(1f - Mathf.SmoothStep(0f, 1f, t / slideSeconds));
                yield return null;
            }
            Place(0f);
        }

        private void Place(float below)
        {
            for (int i = 0; i < papers.Length; i++)
                papers[i].anchoredPosition = paperSpots[i] + Vector2.down * (slideDistance * below);
        }

        // 크게 내려와 찍힌 뒤 잠깐 보여 주고 결과를 넘긴다.
        private IEnumerator Stamp(bool pass)
        {
            stampRing.color = stampText.color = pass ? passColor : refuseColor;
            stampText.text = pass ? "입장" : "거절";
            stampMark.gameObject.SetActive(true);
            for (float t = 0f; t < stampSeconds; t += Time.deltaTime)
            {
                stampMark.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, t / stampSeconds);
                yield return null;
            }
            stampMark.localScale = Vector3.one;
            yield return new WaitForSeconds(holdSeconds);

            var callback = decided;
            Hide();
            callback?.Invoke(pass);
        }

        // PlayerController가 켜지고 꺼지면서 커서 잠금도 함께 바꾼다.
        private void SetPlayerControl(bool on)
        {
            playerController.enabled = on;
            playerInteractor.enabled = on;
        }
    }
}
