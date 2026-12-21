using System.Collections;
using CinemaRush.Player;
using TMPro;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 메인·서브 슬롯 상태를 텍스트로 보여준다. 레이아웃과 스타일은 씬에서 조정한다.
    /// </summary>
    public class HandsHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text mainText;
        [SerializeField] private TMP_Text subText;
        [Tooltip("자세히 보기 중일 때만 켜지는 안내")]
        [SerializeField] private GameObject inspectLabel;

        [Header("양 손이 바쁠 때 안내")]
        [Tooltip("인벤토리 창 위에 뜨는 문구. CanvasGroup이 필요하다")]
        [SerializeField] private CanvasGroup busyMessage;
        [SerializeField, Min(0f)] private float busyRiseDistance = 30f;
        [SerializeField, Min(0.01f)] private float busyFadeIn = 0.25f;
        [SerializeField, Min(0f)] private float busyHold = 1f;
        [SerializeField, Min(0.01f)] private float busyFadeOut = 0.5f;

        private PlayerHands bound;
        private Coroutine busyRoutine;
        private Vector2 busyRestPosition;

        private void Awake()
        {
            if (busyMessage == null) return;
            busyRestPosition = ((RectTransform)busyMessage.transform).anchoredPosition;
            busyMessage.alpha = 0f;
        }

        public void Bind(PlayerHands hands)
        {
            Unbind();
            bound = hands;
            bound.Inventory.Changed += Refresh;
            bound.InspectChanged += SetInspecting;
            bound.HandsBusy += ShowBusyMessage;
            Refresh();
            SetInspecting(bound.IsInspecting);
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (bound == null) return;
            bound.Inventory.Changed -= Refresh;
            bound.InspectChanged -= SetInspecting;
            bound.HandsBusy -= ShowBusyMessage;
            bound = null;
        }

        /// <summary>문구가 아래에서 위로 올라오며 서서히 나타났다가 서서히 사라진다.</summary>
        private void ShowBusyMessage()
        {
            if (busyMessage == null) return;
            if (busyRoutine != null) StopCoroutine(busyRoutine);
            busyRoutine = StartCoroutine(BusyRoutine());
        }

        private IEnumerator BusyRoutine()
        {
            var rect = (RectTransform)busyMessage.transform;
            Vector2 start = busyRestPosition + Vector2.down * busyRiseDistance;

            for (float t = 0f; t < busyFadeIn; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / busyFadeIn);
                busyMessage.alpha = k;
                rect.anchoredPosition = Vector2.Lerp(start, busyRestPosition, k);
                yield return null;
            }
            busyMessage.alpha = 1f;
            rect.anchoredPosition = busyRestPosition;

            yield return new WaitForSecondsRealtime(busyHold);

            for (float t = 0f; t < busyFadeOut; t += Time.unscaledDeltaTime)
            {
                busyMessage.alpha = 1f - t / busyFadeOut;
                yield return null;
            }
            busyMessage.alpha = 0f;
            busyRoutine = null;
        }

        private void SetInspecting(bool inspecting)
        {
            if (inspectLabel != null) inspectLabel.SetActive(inspecting);
        }

        private void Refresh()
        {
            mainText.text = Describe("메인 [R]", bound.Inventory.MainSlot);
            subText.text = Describe("서브 [R]", bound.Inventory.SubSlot);
        }

        private static string Describe(string label, ItemInstance item)
        {
            string name = item == null ? "-" : item.Data.DisplayName;
            return $"{label}\n{name}";
        }
    }
}
