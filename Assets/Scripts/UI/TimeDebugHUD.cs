using CinemaRush.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.UI
{
    /// <summary>
    /// 시간·하루 상태 확인용 임시 HUD. 텍스트 오브젝트는 씬에 두고 내용만 갱신한다.
    /// 영업 시작 상호작용(#11)과 정산 UI(#22)가 생기면 제거한다.
    /// F1 영업 시작, F2 다음 날, F3 배속 ×10 / 원래대로.
    /// </summary>
    public class TimeDebugHUD : MonoBehaviour
    {
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(1f)] private float fastSpeed = 10f;

        private int lastMinute = -1;
        private DayState lastState;
        private int lastDay;
        private float lastSpeed;

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame) gameManager.StartDay();
                if (kb.f2Key.wasPressedThisFrame) gameManager.StartNextDay();
                if (kb.f3Key.wasPressedThisFrame)
                    timeManager.SetSpeed(Mathf.Approximately(timeManager.Speed, 1f) ? fastSpeed : 1f);
            }

            Refresh();
        }

        // 표시 값이 바뀔 때만 문자열을 다시 만든다.
        private void Refresh()
        {
            int minute = Mathf.FloorToInt(timeManager.GameMinutes);
            if (minute == lastMinute && gameManager.State == lastState &&
                gameManager.CurrentDay == lastDay && timeManager.Speed == lastSpeed) return;

            lastMinute = minute;
            lastState = gameManager.State;
            lastDay = gameManager.CurrentDay;
            lastSpeed = timeManager.Speed;

            label.text = $"Day {lastDay}  {lastState}\n" +
                         $"{timeManager.Hour:00}:{timeManager.Minute:00}  x{lastSpeed:0.#}\n" +
                         "F1 영업 시작 / F2 다음 날 / F3 배속";
        }
    }
}
