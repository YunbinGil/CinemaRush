using CinemaRush.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CinemaRush.UI
{
    /// <summary>
    /// 시간·하루 상태 확인용 임시 HUD. 텍스트 오브젝트는 씬에 두고 내용만 갱신한다.
    /// 영업 시작 상호작용(#11)과 정산 UI(#22)가 생기면 제거한다.
    /// F5 영업 시작, F6 다음 날, F7 배속 1 → 2 → 5 → 10 → 1(시계만이 아니라 게임 전체가 빨라진다). ([F3]은 설비 통합 현황판이 쓴다)
    /// </summary>
    public class TimeDebugHUD : MonoBehaviour
    {
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TMP_Text label;
        [SerializeField] private float[] gameSpeeds = { 2f, 5f, 10f };   // 작은 값부터

        private int lastMinute = -1;
        private DayState lastState;
        private int lastDay;
        private float lastSpeed;

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f5Key.wasPressedThisFrame) gameManager.StartDay();
                if (kb.f6Key.wasPressedThisFrame) gameManager.StartNextDay();
                if (kb.f7Key.wasPressedThisFrame && Time.timeScale > 0f) Time.timeScale = NextSpeed();
            }

            Refresh();
        }

        // 지금보다 빠른 첫 단계. 가장 빠른 단계 다음은 1배.
        private float NextSpeed()
        {
            foreach (float speed in gameSpeeds)
                if (speed > Time.timeScale) return speed;
            return 1f;
        }

        // 표시 값이 바뀔 때만 문자열을 다시 만든다.
        private void Refresh()
        {
            int minute = Mathf.FloorToInt(timeManager.GameMinutes);
            if (minute == lastMinute && gameManager.State == lastState &&
                gameManager.CurrentDay == lastDay && Time.timeScale == lastSpeed) return;

            lastMinute = minute;
            lastState = gameManager.State;
            lastDay = gameManager.CurrentDay;
            lastSpeed = Time.timeScale;

            label.text = $"Day {lastDay}  {lastState}\n" +
                         $"{timeManager.Hour:00}:{timeManager.Minute:00}  x{lastSpeed:0.#}\n" +
                         "F5 영업 시작 / F6 다음 날 / F7 배속";
        }
    }
}
