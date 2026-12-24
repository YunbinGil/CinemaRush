using System;
using CinemaRush.Data;
using CinemaRush.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace CinemaRush.UI
{
    /// <summary>
    /// 퍼담기 타이밍 미니게임. [F]를 누르고 있는 동안 원형 바 위를 침이 돌고, 떼서 멈춘 위치가 빨간 구간 안이면 성공(한 번에 가득),
    /// 밖이면 반만 담긴다. 링·구간·침의 모양은 씬에 있고, 여기서는 구간 위치(각도)·침 회전·결과 문구만 갱신한다.
    /// 진행 중에는 이동·상호작용을 잠그고 시점은 유지한다.
    /// </summary>
    public class ScoopTimingGame : MonoBehaviour
    {
        [SerializeField] private ScoopSettings settings;
        [Tooltip("미니게임 전체 패널. 평소에는 꺼 둔다")]
        [SerializeField] private GameObject panel;
        [Tooltip("회전하는 침. 중심이 링 중심과 같고 이미지는 위쪽을 향해야 한다")]
        [SerializeField] private RectTransform needle;
        [Tooltip("성공 구간 부채꼴(Image Type: Filled, Radial 360, Origin Top, Clockwise)")]
        [SerializeField] private Image redZone;
        [SerializeField] private TMP_Text resultText;
        [Tooltip("이동·점프를 잠글 플레이어 컨트롤러")]
        [SerializeField] private PlayerController playerController;
        [Tooltip("상호작용을 잠글 인터랙터")]
        [SerializeField] private PlayerInteractor playerInteractor;

        private Action<int> onFinished;
        private bool running;
        private bool stopped;
        private float needleAngle;        // 위쪽 기준 시계 방향 각도(0~360)
        private float zoneCenter;
        private int resultPoints;
        private float resultTimer;

        public bool IsActive => running;

        /// <summary>컵이 가득 차는 데 필요한 양.</summary>
        public int FullPoints => settings.FullPoints;

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError("ScoopTimingGame: settings 가 비어 있습니다.", this);
                enabled = false;
                return;
            }

            if (redZone != null) redZone.fillAmount = settings.RedDegrees / 360f;
            if (panel != null) panel.SetActive(false);
        }

        /// <summary>한 판을 시작한다. 결과(이번에 담긴 양)를 <paramref name="finished"/>로 넘긴다. 진행 중이면 false.</summary>
        public bool Begin(Action<int> finished)
        {
            if (running || !enabled) return false;

            onFinished = finished;
            running = true;
            stopped = false;
            needleAngle = UnityEngine.Random.Range(0f, 360f);
            zoneCenter = UnityEngine.Random.Range(0f, 360f);
            if (redZone != null)
                redZone.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(zoneCenter - settings.RedDegrees * 0.5f));
            ApplyNeedle();

            if (resultText != null) resultText.text = string.Empty;
            if (panel != null) panel.SetActive(true);
            SetPlayerLocked(true);
            return true;
        }

        /// <summary>진행 중인 판을 결과 없이 끝낸다.</summary>
        public void Cancel()
        {
            if (running) End(cancelled: true);
        }

        private void Update()
        {
            if (!running || SettingsMenuUI.IsOpen) return;

            var keyboard = Keyboard.current;
            if (!stopped)
            {
                if (keyboard != null && keyboard.qKey.wasPressedThisFrame)
                {
                    End(cancelled: true);
                    return;
                }

                bool held = keyboard != null && keyboard.fKey.isPressed;
                if (held)
                {
                    // 시간 배속(디버그)에 영향받지 않게 unscaled 시간을 쓴다. 누르고 있는 동안만 돈다.
                    needleAngle = Mathf.Repeat(needleAngle + 360f / settings.SecondsPerRevolution * Time.unscaledDeltaTime, 360f);
                    ApplyNeedle();
                }
                else
                {
                    Stop();
                }
                return;
            }

            resultTimer -= Time.unscaledDeltaTime;
            if (resultTimer <= 0f) End(cancelled: false);
        }

        private void OnDisable()
        {
            if (running) End(cancelled: true);   // 도중에 꺼지면 잠금이 남지 않게 푼다.
        }

        private void Stop()
        {
            stopped = true;
            resultTimer = settings.ResultSeconds;

            bool hit = Mathf.Abs(Mathf.DeltaAngle(needleAngle, zoneCenter)) <= settings.RedDegrees * 0.5f;
            resultPoints = hit ? settings.HitPoints : settings.MissPoints;
            if (resultText != null) resultText.text = resultPoints >= settings.FullPoints ? "성공!" : "반만 담겼어요";
        }

        private void End(bool cancelled)
        {
            running = false;
            if (panel != null) panel.SetActive(false);
            SetPlayerLocked(false);

            var callback = onFinished;
            onFinished = null;
            if (!cancelled) callback?.Invoke(resultPoints);
        }

        private void SetPlayerLocked(bool locked)
        {
            if (playerController != null) playerController.enabled = !locked;
            if (playerInteractor != null) playerInteractor.enabled = !locked;
        }

        private void ApplyNeedle()
        {
            if (needle != null) needle.localRotation = Quaternion.Euler(0f, 0f, -needleAngle);
        }
    }
}
