using System;
using System.Collections;
using CinemaRush.Data;
using CinemaRush.Screening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.UI
{
    /// <summary>
    /// 무전 보고 때 뜨는 클립보드 점검표. [1]은 이상 없음으로 바로 보내고, [2]부터는 이상 항목을 켜고 끈 뒤
    /// 무전기의 [F](<see cref="Submit"/>)로 보낸다. 커서를 쓰지 않으므로 걸으면서 고를 수 있다.
    /// </summary>
    public class ReportBoardUI : MonoBehaviour
    {
        private const string SendGuide = "[F] 무전 보내기";
        private const string PickGuide = "이상한 것을 먼저 고르세요";

        [SerializeField] private ScreeningCheckManager checks;
        [Tooltip("아래에서 올라오는 클립보드")]
        [SerializeField] private RectTransform board;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text guide;
        [Tooltip("이상 없음의 체크 표시")]
        [SerializeField] private RectTransform clearMark;
        [Tooltip("설정의 보고 항목 순서대로 [2]부터")]
        [SerializeField] private TMP_Text[] itemLabels;
        [SerializeField] private RectTransform[] itemMarks;
        [SerializeField, Min(0.01f)] private float slideSeconds = 0.25f;
        [Tooltip("이상 없음에 체크가 찍힌 채 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float stampSeconds = 0.35f;

        private Action<CheckKind> send;
        private ScreeningCheck target;
        private CheckKind picked;
        private Vector2 shownPosition;
        private bool ready;
        private Coroutine motion;

        public bool IsOpen { get; private set; }

        public void Open(Action<CheckKind> onSend)
        {
            Prepare();
            send = onSend;
            target = checks.ReportTarget;
            picked = CheckKind.None;
            IsOpen = true;

            title.text = $"{target.RoomNumber}관 점검표";
            guide.text = SendGuide;
            clearMark.gameObject.SetActive(false);
            var items = checks.Settings.Items;
            for (int i = 0; i < itemLabels.Length; i++)
            {
                bool used = i < items.Length;
                itemLabels[i].transform.parent.gameObject.SetActive(used);
                if (used) itemLabels[i].text = items[i].label;
                itemMarks[i].gameObject.SetActive(false);
            }

            board.gameObject.SetActive(true);
            Move(Slide(true));
        }

        /// <summary>고른 것을 보낸다. 고른 것이 없으면 안내만 바꾼다.</summary>
        public void Submit()
        {
            if (!IsOpen) return;
            if (picked == CheckKind.None)
            {
                guide.text = PickGuide;
                return;
            }
            Send(picked, 0f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (isActiveAndEnabled) Move(Slide(false));
        }

        private void Update()
        {
            if (!IsOpen) return;
            // 고르는 사이에 마감이 지나면 닫는다.
            if (checks.ReportTarget != target)
            {
                Close();
                return;
            }

            var keyboard = Keyboard.current;
            // 창을 열어 커서가 풀려 있는 동안에는 받지 않는다.
            if (keyboard == null || Cursor.lockState != CursorLockMode.Locked) return;

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                foreach (var mark in itemMarks) mark.gameObject.SetActive(false);
                Stamp(clearMark, true);
                Send(CheckKind.None, stampSeconds);
                return;
            }

            var items = checks.Settings.Items;
            for (int i = 0; i < itemMarks.Length && i < items.Length; i++)
            {
                if (!keyboard[Key.Digit2 + i].wasPressedThisFrame) continue;
                picked ^= items[i].kind;
                Stamp(itemMarks[i], (picked & items[i].kind) != 0);
                guide.text = SendGuide;
            }
        }

        private void Send(CheckKind found, float hold)
        {
            IsOpen = false;
            Move(Slide(false, hold));
            send?.Invoke(found);
        }

        private void Prepare()
        {
            if (ready) return;
            ready = true;
            shownPosition = board.anchoredPosition;
        }

        private void Move(IEnumerator next)
        {
            if (motion != null) StopCoroutine(motion);
            motion = StartCoroutine(next);
        }

        private void Stamp(RectTransform mark, bool on)
        {
            mark.gameObject.SetActive(on);
            if (on) StartCoroutine(Pop(mark));
        }

        // 크게 찍혔다가 제 크기로 줄어든다.
        private static IEnumerator Pop(RectTransform mark)
        {
            const float seconds = 0.14f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                mark.localScale = Vector3.one * Mathf.Lerp(1.9f, 1f, t / seconds);
                yield return null;
            }
            mark.localScale = Vector3.one;
        }

        private IEnumerator Slide(bool show, float wait = 0f)
        {
            if (wait > 0f) yield return new WaitForSeconds(wait);

            Vector2 hidden = new Vector2(shownPosition.x, -board.rect.height - 40f);
            Vector2 from = show ? hidden : board.anchoredPosition;
            Vector2 to = show ? shownPosition : hidden;
            for (float t = 0f; t < slideSeconds; t += Time.unscaledDeltaTime)
            {
                board.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / slideSeconds));
                yield return null;
            }
            board.anchoredPosition = to;
            if (!show) board.gameObject.SetActive(false);
            motion = null;
        }
    }
}
