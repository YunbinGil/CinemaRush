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
        [Tooltip("별 왼쪽의 숫자")]
        [SerializeField] private TMP_Text value;
        [Tooltip("튀는 조각. 여러 번 겹쳐도 되게 몇 개를 둔다")]
        [SerializeField] private RectTransform[] pieces;
        [Tooltip("별 그림 좌우의 빈 여백(그림 폭에 대한 비율)")]
        [SerializeField, Range(0f, 0.4f)] private float padding = 0.1f;
        [SerializeField, Min(0.1f)] private float flySeconds = 0.7f;

        private float known;
        private int nextPiece;
        private Vector2 rowRest;
        private bool started;

        private void Awake() => rowRest = row.anchoredPosition;

        private void OnEnable()
        {
            reputation.Changed += HandleChanged;
            if (started) Restore();
        }

        private void OnDisable() => reputation.Changed -= HandleChanged;

        // 평판 관리자의 Awake가 시작값을 채운 뒤에 처음 그린다.
        private void Start()
        {
            started = true;
            Restore();
        }

        private void Restore()
        {
            foreach (var piece in pieces) piece.gameObject.SetActive(false);
            row.anchoredPosition = rowRest;
            row.localScale = Vector3.one;
            known = reputation.Stars;
            Fill(known);
        }

        private void HandleChanged()
        {
            float before = known;
            known = reputation.Stars;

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
