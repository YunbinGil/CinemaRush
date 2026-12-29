using System;
using System.Collections;
using CinemaRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CinemaRush.Tutorial
{
    /// <summary>튜토리얼 안내 패널과 진행 바. 모양은 씬에 두고 여기서는 문구, 칸의 상태, 표시 여부만 바꾼다.</summary>
    public class TutorialHUD : MonoBehaviour
    {
        [Serializable]
        private struct Node
        {
            public GameObject root;
            public Image disc;
            public TMP_Text label;
            [Tooltip("앞 칸과 잇는 선. 첫 칸은 비운다")]
            public Image link;
        }

        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text label;

        [Header("문구 전환")]
        [Tooltip("무전 팝업. 떠 있는 동안에는 안내를 감추고, 사라진 뒤에 띄운다")]
        [SerializeField] private HintPopup radio;
        [SerializeField] private CanvasGroup panelGroup;
        [Tooltip("단계를 마치면 문구 대신 잠깐 보이는 완료 표시")]
        [SerializeField] private CanvasGroup doneMark;
        [SerializeField] private GameObject doneBorder;
        [Tooltip("완료 표시가 커졌다 돌아오며 나타나는 시간")]
        [SerializeField, Min(0.01f)] private float donePopSeconds = 0.35f;
        [SerializeField, Min(1f)] private float donePopScale = 1.3f;
        [Tooltip("나타난 뒤 머무는 시간")]
        [SerializeField, Min(0f)] private float doneSeconds = 0.6f;
        [SerializeField, Min(0f)] private float fadeOutSeconds = 0.2f;
        [SerializeField, Min(0f)] private float slideSeconds = 0.3f;
        [Tooltip("새 안내가 내려오기 시작하는 높이")]
        [SerializeField, Min(0f)] private float slideDistance = 40f;

        [Header("진행 바")]
        [SerializeField] private GameObject progress;
        [SerializeField] private Node[] nodes;
        [SerializeField] private Sprite doneSprite;
        [SerializeField] private Sprite currentSprite;
        [SerializeField] private Sprite waitingSprite;
        [SerializeField] private Color doneTextColor = new Color(1f, 0.88f, 0.55f);
        [SerializeField] private Color currentTextColor = new Color(1f, 0.55f, 0.2f);
        [SerializeField] private Color waitingTextColor = Color.white;
        [SerializeField] private Color reachedLinkColor = new Color(1f, 0.82f, 0.25f);
        [SerializeField] private Color waitingLinkColor = new Color(0.6f, 0.57f, 0.55f);
        [SerializeField, Min(1f)] private float currentScale = 1.15f;

        private RectTransform panelRect;
        private Vector2 rest;
        private string target = string.Empty;
        private string shown = string.Empty;
        private bool completed;

        private void Awake()
        {
            panelRect = (RectTransform)panel.transform;
            rest = panelRect.anchoredPosition;
            panel.SetActive(false);
            progress.SetActive(false);
        }

        private void OnEnable()
        {
            shown = string.Empty;
            ResetDone();
            panel.SetActive(false);
            StartCoroutine(Present());
        }

        /// <summary>
        /// 문구와 진행 바를 띄운다. 문구가 비어 있으면 패널을 숨기고,
        /// 칸 이름이 없거나 <paramref name="stage"/>가 0이면 진행 바를 숨긴다.
        /// <paramref name="previousDone"/>이면 보이던 안내에 완료 표시를 하고 나서 바꾼다.
        /// </summary>
        public void Show(string message, string[] stageNames = null, int stage = 0, bool previousDone = false)
        {
            target = message ?? string.Empty;
            completed |= previousDone;

            bool visible = stageNames != null && stageNames.Length > 0 && stage > 0;
            progress.SetActive(visible);
            if (!visible) return;

            int current = stage - 1;
            for (int i = 0; i < nodes.Length; i++)
            {
                var node = nodes[i];
                bool used = i < stageNames.Length;
                node.root.SetActive(used);
                if (!used) continue;

                node.disc.sprite = i < current ? doneSprite : i == current ? currentSprite : waitingSprite;
                node.disc.transform.localScale = Vector3.one * (i == current ? currentScale : 1f);
                node.label.text = stageNames[i];
                node.label.color = i < current ? doneTextColor : i == current ? currentTextColor : waitingTextColor;
                if (node.link != null) node.link.color = i <= current ? reachedLinkColor : waitingLinkColor;
            }
        }

        // 완료 표시 → 사라짐 → 무전이 끝나기를 기다림 → 위에서 새 안내. 게임 시간이 멈춰도 움직이게 실제 시간을 쓴다.
        private IEnumerator Present()
        {
            while (true)
            {
                if (completed)
                {
                    completed = false;
                    if (shown.Length > 0)
                    {
                        yield return Celebrate();
                        yield return Leave();
                    }
                }
                else if (radio.IsShowing || target != shown)
                {
                    if (shown.Length > 0) yield return Leave();
                    else if (!radio.IsShowing) yield return Enter();
                }
                yield return null;
            }
        }

        private IEnumerator Enter()
        {
            shown = target;
            if (shown.Length == 0) yield break;
            label.text = shown;
            panelGroup.alpha = 0f;
            panel.SetActive(true);
            for (float t = 0f; t < slideSeconds; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / slideSeconds, 3f);
                panelGroup.alpha = k;
                panelRect.anchoredPosition = rest + Vector2.up * (slideDistance * (1f - k));
                yield return null;
            }
            panelGroup.alpha = 1f;
            panelRect.anchoredPosition = rest;
        }

        private IEnumerator Leave()
        {
            for (float t = 0f; t < fadeOutSeconds; t += Time.unscaledDeltaTime)
            {
                panelGroup.alpha = 1f - t / fadeOutSeconds;
                yield return null;
            }
            panel.SetActive(false);
            panelRect.anchoredPosition = rest;
            ResetDone();
            shown = string.Empty;
        }

        // 상자는 그대로 두고, 글이 사라진 자리에 완료 표시가 커졌다 줄며 나타난다.
        private IEnumerator Celebrate()
        {
            for (float t = 0f; t < fadeOutSeconds; t += Time.unscaledDeltaTime)
            {
                label.alpha = 1f - t / fadeOutSeconds;
                yield return null;
            }
            label.alpha = 0f;
            doneBorder.SetActive(true);
            doneMark.gameObject.SetActive(true);
            var mark = doneMark.transform;
            for (float t = 0f; t < donePopSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / donePopSeconds;
                doneMark.alpha = Mathf.Clamp01(k * 2f);
                float scale = k < 0.6f ? Mathf.Lerp(0.5f, donePopScale, k / 0.6f) : Mathf.Lerp(donePopScale, 1f, (k - 0.6f) / 0.4f);
                mark.localScale = Vector3.one * scale;
                yield return null;
            }
            doneMark.alpha = 1f;
            mark.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(doneSeconds);
        }

        // 글은 끄지 않고 투명하게만 한다. 끄면 상자가 빈 크기로 줄어든다.
        private void ResetDone()
        {
            label.alpha = 1f;
            doneMark.gameObject.SetActive(false);
            doneBorder.SetActive(false);
        }
    }
}
