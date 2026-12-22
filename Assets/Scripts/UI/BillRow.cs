using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.UI
{
    /// <summary>빌지 체크리스트의 한 줄. 다 채운 줄에는 손으로 그은 듯한 색연필 줄을 긋는다.</summary>
    public class BillRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text countText;
        [Tooltip("가로로 채워지는(Filled) 이미지")]
        [SerializeField] private Image stroke;
        [Tooltip("색연필 획 모양. 줄마다 하나를 고른다")]
        [SerializeField] private Sprite[] strokeSprites;
        [Tooltip("줄마다 기울어지는 최대 각도(도)")]
        [SerializeField, Range(0f, 10f)] private float maxTilt = 2f;
        [Tooltip("줄마다 위아래로 어긋나는 최대 거리")]
        [SerializeField, Min(0f)] private float maxShift = 3f;
        [Tooltip("글자 양옆으로 더 긋는 길이")]
        [SerializeField, Min(0f)] private float overshoot = 12f;
        [SerializeField, Min(0f)] private float drawSeconds = 0.25f;

        private Coroutine drawing;

        public void Show(string label, string count, bool done, int seed, bool animate)
        {
            gameObject.SetActive(true);
            nameText.text = label;
            countText.text = count;

            if (drawing != null) StopCoroutine(drawing);
            drawing = null;
            stroke.enabled = done;
            if (!done) return;

            // 같은 빌지의 같은 줄은 다시 열어도 같은 모양이 되도록 씨앗값으로 고른다.
            var random = new System.Random(seed);
            stroke.sprite = strokeSprites[random.Next(strokeSprites.Length)];
            RectTransform rect = stroke.rectTransform;
            float width = nameText.GetPreferredValues(label).x + overshoot * 2f;
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(-overshoot * (float)(0.4 + random.NextDouble()),
                (float)(random.NextDouble() * 2.0 - 1.0) * maxShift);
            rect.localRotation = Quaternion.Euler(0f, 0f, (float)(random.NextDouble() * 2.0 - 1.0) * maxTilt);

            stroke.fillAmount = animate ? 0f : 1f;
            if (animate) drawing = StartCoroutine(Draw());
        }

        public void Hide() => gameObject.SetActive(false);

        private IEnumerator Draw()
        {
            for (float t = 0f; t < drawSeconds; t += Time.deltaTime)
            {
                stroke.fillAmount = t / drawSeconds;
                yield return null;
            }
            stroke.fillAmount = 1f;
            drawing = null;
        }
    }
}
