using System;
using System.Collections;
using System.Collections.Generic;
using CinemaRush.Customers;
using CinemaRush.Player;
using CinemaRush.Screening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.UI
{
    /// <summary>
    /// 카운터에 펼치는 영화표. 검표 때와 같은 모양의 표가 아래에서 올라오고, 고른 표가 맞으면 발권 도장이 찍히며 닫힌다.
    /// [Q]로 닫는다. 오브젝트·레이아웃·스타일은 씬에 두고 여기서는 값과 표시, 움직임만 바꾼다.
    /// </summary>
    public class TicketCounterUI : MonoBehaviour
    {
        [SerializeField] private ScreeningManager screenings;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private GameObject panel;
        [Tooltip("올라오고 내려가는 부분")]
        [SerializeField] private RectTransform sheet;
        [Tooltip("왼쪽부터. 이 수보다 많은 회차는 보이지 않는다")]
        [SerializeField] private TicketSlot[] slots;
        [SerializeField, Min(0.05f)] private float slideSeconds = 0.35f;
        [SerializeField, Min(0f)] private float slideDistance = 700f;
        [SerializeField, Min(0.05f)] private float stampSeconds = 0.2f;
        [SerializeField, Min(0f)] private float holdSeconds = 0.6f;
        [Tooltip("손님 머리를 화면 가운데에서 위로 올려 두는 정도(시야각 비율)")]
        [SerializeField, Range(0f, 0.5f)] private float faceAbove = 0.22f;

        private Func<ScreeningSession, bool> pick;
        private Action closed;
        private InputAction cancelAction;
        private Vector2 home;
        private bool sold;

        public bool IsOpen => pick != null;

        private void Awake()
        {
            cancelAction = inputActions.FindAction("Player/Cancel", true);
            home = sheet.anchoredPosition;
            foreach (var slot in slots) slot.Picked += HandlePicked;
            panel.SetActive(false);
        }

        /// <summary>
        /// 표를 펼친다. 고를 때마다 <paramref name="onPick"/>을 부르고 true면 도장을 찍고 닫는다.
        /// [Q]로 그만두면 <paramref name="onClosed"/>를 부른다.
        /// </summary>
        public void Show(IReadOnlyList<ScreeningSession> offers, Func<ScreeningSession, int> startOf, Customer customer,
            Func<ScreeningSession, bool> onPick, Action onClosed)
        {
            pick = onPick;
            closed = onClosed;
            sold = false;
            Refresh(offers, startOf);
            panel.SetActive(true);
            SetPlayerControl(false);
            // 플레이어 조작을 끄면 입력 액션도 꺼지므로 [Q]만 다시 켠다.
            cancelAction.Enable();
            playerController.LookToward(customer.Appearance.Head.position, faceAbove);
            StopAllCoroutines();
            StartCoroutine(SlideIn());
        }

        /// <summary>회차가 바뀌었을 수 있으므로 다시 채운다. 내용이 같으면 그대로 둔다.</summary>
        public void Refresh(IReadOnlyList<ScreeningSession> offers, Func<ScreeningSession, int> startOf)
        {
            if (sold) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (i < offers.Count) slots[i].Show(offers[i], screenings.NumberOf(offers[i].Room), startOf(offers[i]));
                else slots[i].Hide();
            }
        }

        /// <summary>아무것도 부르지 않고 닫는다.</summary>
        public void Hide()
        {
            if (!IsOpen) return;
            pick = null;
            closed = null;
            StopAllCoroutines();
            panel.SetActive(false);
            SetPlayerControl(true);
        }

        private void Update()
        {
            if (!IsOpen || sold || SettingsMenuUI.IsOpen || !cancelAction.WasPressedThisFrame()) return;
            var callback = closed;
            Hide();
            callback?.Invoke();
        }

        private void HandlePicked(TicketSlot slot)
        {
            if (!IsOpen || sold || !pick(slot.Session)) return;
            sold = true;
            StartCoroutine(Stamp(slot));
        }

        private IEnumerator SlideIn()
        {
            for (float t = 0f; t < slideSeconds; t += Time.deltaTime)
            {
                sheet.anchoredPosition = home + Vector2.down * (slideDistance * (1f - Mathf.SmoothStep(0f, 1f, t / slideSeconds)));
                yield return null;
            }
            sheet.anchoredPosition = home;
        }

        private IEnumerator Stamp(TicketSlot slot)
        {
            yield return slot.Stamp(stampSeconds);
            yield return new WaitForSeconds(holdSeconds);
            Hide();
        }

        private void SetPlayerControl(bool on)
        {
            playerController.enabled = on;
            playerInteractor.enabled = on;
        }
    }
}
