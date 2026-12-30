using System.Globalization;
using CinemaRush.Core;
using CinemaRush.Data;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 폐점 화면. 셔터가 내려오고 안내문이 붙은 뒤 평점이 한 줄씩 적힌다.
    /// 시간은 <see cref="SettlementUI"/>가 <see cref="At"/>로 넘기고, 오브젝트·레이아웃·스타일은 씬에 둔다.
    /// </summary>
    public class ClosureView : MonoBehaviour
    {
        /// <summary>연출 전체 길이(초).</summary>
        public const float Duration = 5.4f;

        private const float ShutterSeconds = 1.5f;
        private const float ShakeAt = 0.82f, ShakeSeconds = 0.35f, ShakePixels = 12f;
        private const float NoticeAt = 1.8f, NoticeSeconds = 0.45f;
        private const float LineAt = 2.5f, LineGap = 0.5f, LineSeconds = 0.3f, LineSlide = 24f;
        private const float ReasonAt = 4.3f, ReasonSeconds = 0.4f;
        private const float ButtonAt = 5f, ButtonSeconds = 0.4f;

        [SerializeField] private SaveSystem saveSystem;
        [SerializeField] private string titleScene = "Title";

        [Header("그림")]
        [SerializeField] private GameObject root;
        [Tooltip("셔터가 바닥에 닿을 때 흔드는 것")]
        [SerializeField] private RectTransform stage;
        [Tooltip("마스크 안에서 내려온다")]
        [SerializeField] private RectTransform shutter;

        [Header("안내문")]
        [SerializeField] private RectTransform notice;
        [SerializeField] private CanvasGroup noticeGroup;
        [Tooltip("낮은 평점이 이어진 날을 위에서부터 적는다")]
        [SerializeField] private TMP_Text[] ratingLines;
        [SerializeField] private CanvasGroup reasonGroup;
        [SerializeField] private TMP_Text reasonText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Color debtColor = new Color32(0xa8, 0x36, 0x2e, 0xff);

        [Header("버튼")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button titleButton;

        private float[] lineX;
        private float noticeTilt;
        private int lineCount;
        private bool prepared;

        public void Hide()
        {
            Prepare();
            root.SetActive(false);
        }

        public void Show(DayReport report, GameConfig config)
        {
            Prepare();
            Fill(report, config);
            root.SetActive(true);
            At(0f);
        }

        /// <summary>연출이 시작하고 seconds초 뒤의 모습.</summary>
        public void At(float seconds)
        {
            shutter.anchoredPosition = new Vector2(shutter.anchoredPosition.x,
                shutter.rect.height * (1f - Drop(Mathf.Clamp01(seconds / ShutterSeconds))));

            float shake = Mathf.Clamp01((seconds - ShakeAt) / ShakeSeconds);
            float power = seconds < ShakeAt ? 0f : (1f - shake) * ShakePixels;
            stage.anchoredPosition = new Vector2(Mathf.Sin(shake * 37f), Mathf.Cos(shake * 29f)) * power;

            // 크게 날아와 탁 붙는다.
            float k = Mathf.Clamp01((seconds - NoticeAt) / NoticeSeconds);
            float scale = k < 0.7f ? Mathf.Lerp(1.8f, 0.95f, k / 0.7f) : Mathf.Lerp(0.95f, 1f, (k - 0.7f) / 0.3f);
            notice.localScale = new Vector3(scale, scale, 1f);
            notice.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(noticeTilt - 10f, noticeTilt, Mathf.Clamp01(k / 0.7f)));
            noticeGroup.alpha = Mathf.Clamp01(k / 0.5f);

            for (int i = 0; i < lineCount; i++)
            {
                float line = Mathf.Clamp01((seconds - LineAt - i * LineGap) / LineSeconds);
                var rect = ratingLines[i].rectTransform;
                rect.anchoredPosition = new Vector2(lineX[i] - LineSlide * (1f - line), rect.anchoredPosition.y);
                ratingLines[i].alpha = line;
            }

            reasonGroup.alpha = Mathf.Clamp01((seconds - ReasonAt) / ReasonSeconds);

            float pop = Mathf.Clamp01((seconds - ButtonAt) / ButtonSeconds);
            float size = pop >= 1f ? 1f : pop < 0.7f ? Mathf.Lerp(0f, 1.12f, pop / 0.7f) : Mathf.Lerp(1.12f, 1f, (pop - 0.7f) / 0.3f);
            retryButton.transform.localScale = titleButton.transform.localScale = new Vector3(size, size, 1f);
            retryButton.interactable = titleButton.interactable = seconds >= Duration;
        }

        // 떨어지며 빨라지고, 바닥에서 두 번 튄다.
        private static float Drop(float k)
        {
            if (k < 0.55f) return Mathf.Pow(k / 0.55f, 2f);
            if (k < 0.83f) return 1f - 0.07f * Mathf.Sin(Mathf.PI * (k - 0.55f) / 0.28f);
            return 1f - 0.02f * Mathf.Sin(Mathf.PI * (k - 0.83f) / 0.17f);
        }

        private void Prepare()
        {
            if (prepared) return;
            prepared = true;
            retryButton.onClick.AddListener(saveSystem.RestartFromSave);
            titleButton.onClick.AddListener(() => SceneManager.LoadScene(titleScene));
            noticeTilt = Mathf.DeltaAngle(0f, notice.localEulerAngles.z);
            lineX = new float[ratingLines.Length];
            for (int i = 0; i < ratingLines.Length; i++) lineX[i] = ratingLines[i].rectTransform.anchoredPosition.x;
        }

        private void Fill(DayReport report, GameConfig config)
        {
            // 줄보다 이어진 날이 많으면 마지막 날들을 적는다.
            var stars = report.LowStars;
            lineCount = Mathf.Min(stars.Count, ratingLines.Length);
            for (int i = 0; i < ratingLines.Length; i++)
            {
                ratingLines[i].gameObject.SetActive(i < lineCount);
                if (i >= lineCount) continue;
                int back = lineCount - 1 - i;
                ratingLines[i].text = $"{report.Day - back}일차 평점 {Stars(stars[stars.Count - 1 - back])}";
            }

            reasonText.text = $"평점 {Stars(config.ClosureStars)} 미만이 {config.ClosureDays}일 연속되어\n영업을 종료합니다.";

            int balance = report.Ledger.ClosingBalance;
            string money = $"{balance.ToString("N0", CultureInfo.InvariantCulture)}원";
            if (balance < 0) money = $"<color=#{ColorUtility.ToHtmlStringRGB(debtColor)}>{money}</color>";
            summaryText.text = $"운영 {report.Day}일 · 최종 잔고 {money}";
        }

        private static string Stars(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
