using System.Collections;
using CinemaRush.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>
    /// 평판을 별 5개와 숫자로 보여 준다. 평판이 깎이면 별에서 조각이 튀어 떨어지고,
    /// 오르면 조각이 날아와 붙은 뒤 별이 찬다. 별과 조각은 씬에 두고 여기서는 채운 정도와 움직임만 바꾼다.
    /// </summary>
    public class ReputationStarsUI : MonoBehaviour
    {
        [SerializeField] private ReputationManager reputation;
        [Tooltip("흔들리고 커지는 별 줄")]
        [SerializeField] private RectTransform row;
        [Tooltip("왼쪽부터 금색 별. 가로로 채우는 Image")]
        [SerializeField] private Image[] fills;
        [Tooltip("별 옆의 숫자")]
        [SerializeField] private TMP_Text value;
        [Tooltip("바뀐 만큼이 떠오르는 글자")]
        [SerializeField] private TMP_Text popup;
        [SerializeField] private Color rise = new Color(1f, 0.82f, 0.29f);
        [SerializeField] private Color drop = new Color(1f, 0.52f, 0.45f);
        [Tooltip("튀는 조각. 여러 번 겹쳐도 되게 몇 개를 둔다")]
        [SerializeField] private RectTransform[] pieces;
        [Tooltip("별 그림 좌우의 빈 여백(그림 폭에 대한 비율)")]
        [SerializeField, Range(0f, 0.4f)] private float padding = 0.1f;
        [SerializeField, Min(0.1f)] private float flySeconds = 0.7f;

        private float known;
        private int nextPiece;
        private Vector2 rowRest;
        private int startedFrame = -1;
        private Vector2 popupRest;
        private Coroutine popping;

        private void Awake()
        {
            rowRest = row.anchoredPosition;
            popupRest = popup.rectTransform.anchoredPosition;
        }

        private void OnEnable()
        {
            reputation.Changed += HandleChanged;
            if (startedFrame >= 0) Restore();
        }

        private void OnDisable() => reputation.Changed -= HandleChanged;

        // 평판 관리자의 Awake가 시작값을 채운 뒤에 처음 그린다.
        private void Start()
        {
            startedFrame = Time.frameCount;
            Restore();
        }

        private void Restore()
        {
            foreach (var piece in pieces) piece.gameObject.SetActive(false);
            popup.gameObject.SetActive(false);
            row.anchoredPosition = rowRest;
            row.localScale = Vector3.one;
            known = reputation.Stars;
            Fill(known);
        }

        private void HandleChanged()
        {
            float before = known;
            known = reputation.Stars;

            // 첫 프레임의 변화는 저장을 불러온 것이라 연출 없이 그린다.
            if (Time.frameCount == startedFrame)
            {
                Restore();
                return;
            }

            if (popping != null) StopCoroutine(popping);
            popping = StartCoroutine(Pop(known - before));

            // 조각이 나가고 들어오는 별: 깎일 때는 깎이기 전 끝, 오를 때는 오른 뒤의 끝.
            float edge = Mathf.Max(before, known);
            int star = Mathf.Clamp(Mathf.CeilToInt(edge) - 1, 0, fills.Length - 1);
            var piece = pieces[nextPiece++ % pieces.Length];

            if (known < before)
            {
                Fill(known);
                StartCoroutine(Fall(piece, fills[star].rectTransform.position));
                StartCoroutine(Shake());
            }
            else StartCoroutine(FlyIn(piece, fills[star].rectTransform));
        }

        private void Fill(float stars)
        {
            value.text = stars.ToString("0.00");
            for (int i = 0; i < fills.Length; i++)
            {
                float amount = Mathf.Clamp01(stars - i);
                // 여백을 빼고 별 모양 안에서만 채워야 작은 변화가 보인다.
                fills[i].fillAmount = amount <= 0f ? 0f : amount >= 1f ? 1f : Mathf.Lerp(padding, 1f - padding, amount);
            }
        }

        // 커지며 나타났다가 위로 올라가며 사라진다.
        private IEnumerator Pop(float delta)
        {
            popup.text = $"{(delta > 0f ? "▲" : "▼")} {Mathf.Abs(delta):0.00}";
            popup.color = delta > 0f ? rise : drop;
            popup.gameObject.SetActive(true);
            var rect = popup.rectTransform;
            const float seconds = 1.2f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                float enter = Mathf.Clamp01(k / 0.2f);
                rect.anchoredPosition = popupRest + Vector2.up * (-14f * (1f - enter) + 26f * Mathf.InverseLerp(0.6f, 1f, k));
                rect.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Mathf.Clamp01(k / 0.35f) * Mathf.PI));
                popup.alpha = enter * (1f - Mathf.InverseLerp(0.8f, 1f, k));
                yield return null;
            }
            popup.gameObject.SetActive(false);
        }

        // 왼쪽 아래로 튀었다가 돌면서 떨어진다.
        private IEnumerator Fall(RectTransform piece, Vector3 from)
        {
            piece.gameObject.SetActive(true);
            piece.position = from;
            Vector2 start = piece.anchoredPosition;
            var velocity = new Vector2(Random.Range(-260f, -120f), Random.Range(80f, 180f));
            var image = piece.GetComponent<Image>();
            float seconds = flySeconds * 1.3f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                piece.anchoredPosition = start + velocity * t + Vector2.down * (450f * t * t);
                piece.localRotation = Quaternion.Euler(0f, 0f, 420f * t);
                piece.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, t / seconds);
                image.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(seconds * 0.6f, seconds, t));
                yield return null;
            }
            piece.gameObject.SetActive(false);
        }

        // 아래쪽에서 날아와 별에 붙으면 별이 차고 한 번 커진다.
        private IEnumerator FlyIn(RectTransform piece, RectTransform target)
        {
            piece.gameObject.SetActive(true);
            piece.GetComponent<Image>().color = Color.white;
            piece.position = target.position;
            Vector2 end = piece.anchoredPosition;
            Vector2 start = end + new Vector2(-420f, -300f);
            Vector2 bend = end + new Vector2(-60f, -260f);
            for (float t = 0f; t < flySeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / flySeconds;
                k *= k;
                piece.anchoredPosition = Vector2.Lerp(Vector2.Lerp(start, bend, k), Vector2.Lerp(bend, end, k), k);
                piece.localRotation = Quaternion.Euler(0f, 0f, -360f * (1f - k));
                piece.localScale = Vector3.one * Mathf.Lerp(2.2f, 0.8f, k);
                yield return null;
            }
            piece.gameObject.SetActive(false);
            Fill(known);

            const float popSeconds = 0.25f;
            for (float t = 0f; t < popSeconds; t += Time.unscaledDeltaTime)
            {
                row.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t / popSeconds * Mathf.PI));
                yield return null;
            }
            row.localScale = Vector3.one;
        }

        private IEnumerator Shake()
        {
            const float seconds = 0.3f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                row.anchoredPosition = rowRest + Vector2.right * (Mathf.Sin(t * 60f) * 8f * (1f - t / seconds));
                yield return null;
            }
            row.anchoredPosition = rowRest;
        }
    }
}
