using System.Collections;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 잠깐 나타났다 사라지는 조작 도움말(예: "[Q] 닫기"). 모양은 프리팹(HintPopup)에 두고 여기서는 글과 투명도만 바꾼다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HintPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [SerializeField, Min(0f)] private float fadeSeconds = 0.4f;
        [SerializeField, Min(0f)] private float holdSeconds = 2f;
        [Tooltip("켜면 holdSeconds 뒤에 사라지지 않고 Hide를 부를 때까지 남는다")]
        [SerializeField] private bool stayUntilHidden;

        private CanvasGroup group;
        private Coroutine routine;

        private CanvasGroup Group => group != null ? group : (group = GetComponent<CanvasGroup>());

        /// <summary>나타나기 시작해 다 사라질 때까지 true</summary>
        public bool IsShowing => routine != null;

        private void Awake() => Group.alpha = 0f;

        /// <summary>"[키] 설명"을 띄운다. 이미 떠 있으면 처음부터 다시 띄운다.</summary>
        public void Show(string key, string description) => Show($"<color=#FFD10D>[{key}]</color> {description}");

        /// <summary>문구를 그대로 띄운다. 이미 떠 있으면 처음부터 다시 띄운다.</summary>
        public void Show(string message)
        {
            Hide();
            text.text = message;
            routine = StartCoroutine(Play());
        }

        public void Hide()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            Group.alpha = 0f;
        }

        // 게임 시간이 멈춰 있어도 보이도록 실제 시간을 쓴다.
        private IEnumerator Play()
        {
            yield return Fade(0f, 1f);
            // routine을 남겨 두어 IsShowing이 Hide까지 true로 있게 한다.
            if (stayUntilHidden) yield break;
            yield return new WaitForSecondsRealtime(holdSeconds);
            yield return Fade(1f, 0f);
            routine = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                Group.alpha = Mathf.Lerp(from, to, t / fadeSeconds);
                yield return null;
            }
            Group.alpha = to;
        }
    }
}
