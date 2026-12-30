using System.Collections;
using CinemaRush.Core;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 잔고 표시. 돈을 벌면 금액이 적힌 표가 발권기에서 뽑혀 나왔다가 뜯겨 떨어지고 잔고가 올라간다.
    /// 평판은 <see cref="ReputationStarsUI"/>가 같은 표의 윗칸에 보여 준다.
    /// </summary>
    public class EconomyHUD : MonoBehaviour
    {
        [SerializeField] private EconomyManager economy;
        [SerializeField] private TMP_Text balanceText;
        [Tooltip("돈을 벌면 한 번 커지는 본 표")]
        [SerializeField] private RectTransform ticket;
        [Tooltip("뽑혀 나오는 표. 제자리가 다 나온 위치")]
        [SerializeField] private RectTransform slip;
        [SerializeField] private CanvasGroup slipAlpha;
        [SerializeField] private TMP_Text slipText;
        [SerializeField, Min(0.05f)] private float printSeconds = 0.35f;
        [SerializeField, Min(0f)] private float holdSeconds = 0.8f;
        [SerializeField, Min(0.05f)] private float fallSeconds = 0.6f;
        [SerializeField, Min(0.05f)] private float countSeconds = 0.5f;

        private readonly char[] chars = new char[24];
        private int known;
        private int shown;
        private int startedFrame = -1;
        private Coroutine counting;
        private Coroutine printing;

        private void OnEnable()
        {
            economy.Changed += HandleChanged;
            if (startedFrame >= 0) Restore();
        }

        private void OnDisable() => economy.Changed -= HandleChanged;

        // 매니저의 Awake가 시작값을 채운 뒤에 처음 그린다.
        private void Start()
        {
            startedFrame = Time.frameCount;
            Restore();
        }

        private void Restore()
        {
            slip.gameObject.SetActive(false);
            ticket.localScale = Vector3.one;
            known = economy.Balance;
            Show(known);
        }

        private void HandleChanged()
        {
            int gain = economy.Balance - known;
            known = economy.Balance;

            // 첫 프레임의 변화는 저장을 불러온 것이라 연출 없이 적는다.
            if (Time.frameCount == startedFrame)
            {
                Restore();
                return;
            }

            if (counting != null) StopCoroutine(counting);
            counting = StartCoroutine(Count());
            if (gain <= 0) return;

            if (printing != null) StopCoroutine(printing);
            slipText.text = $"+{gain:N0}원";
            printing = StartCoroutine(Print());
        }

        private IEnumerator Count()
        {
            int from = shown;
            for (float t = 0f; t < countSeconds; t += Time.unscaledDeltaTime)
            {
                Show(Mathf.RoundToInt(Mathf.Lerp(from, known, t / countSeconds)));
                yield return null;
            }
            Show(known);
        }

        // 위에서 뽑혀 나와 잠깐 머문 뒤, 뜯겨서 왼쪽 아래로 돌며 떨어진다.
        private IEnumerator Print()
        {
            slip.gameObject.SetActive(true);
            slipAlpha.alpha = 1f;
            slip.localRotation = Quaternion.identity;
            float hidden = slip.rect.height;
            for (float t = 0f; t < printSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / printSeconds;
                slip.anchoredPosition = new Vector2(0f, hidden * (1f - k));
                ticket.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            slip.anchoredPosition = Vector2.zero;
            ticket.localScale = Vector3.one;

            for (float t = 0f; t < holdSeconds; t += Time.unscaledDeltaTime) yield return null;

            for (float t = 0f; t < fallSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / fallSeconds;
                slip.anchoredPosition = new Vector2(-40f * k, -150f * k * k);
                slip.localRotation = Quaternion.Euler(0f, 0f, 18f * k);
                slipAlpha.alpha = 1f - k * k;
                yield return null;
            }
            slip.gameObject.SetActive(false);
        }

        // 세는 동안 매 프레임 문자열을 만들지 않도록 글자를 직접 채운다.
        private void Show(int amount)
        {
            shown = amount;
            int end = chars.Length;
            chars[--end] = '원';
            long rest = System.Math.Abs((long)amount);
            int digits = 0;
            do
            {
                if (digits > 0 && digits % 3 == 0) chars[--end] = ',';
                chars[--end] = (char)('0' + rest % 10);
                rest /= 10;
                digits++;
            } while (rest > 0);
            if (amount < 0) chars[--end] = '-';
            balanceText.SetCharArray(chars, end, chars.Length - end);
        }
    }
}
