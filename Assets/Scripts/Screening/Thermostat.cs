using CinemaRush.Data;
using TMPro;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 콘솔실 벽의 관별 에어컨 온도조절기. ▲▼(<see cref="ThermostatButton"/>)로 설정 온도를 바꾼다.
    /// 온도 이상을 맞게 보고하면 실내 온도가 뜨고 버튼이 풀린다. 누르기를 멈추고 잠깐 지나면 관 온도가 설정 온도를 따라가며,
    /// 평소 범위면 조절이 끝난다. 보고 전에는 실내 온도를 감춰 콘솔실에서 답을 알 수 없게 한다.
    /// </summary>
    public class Thermostat : MonoBehaviour
    {
        private const string Hidden = "--.-";

        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private ScreenRoom room;
        [SerializeField] private TMP_Text roomReading;
        [SerializeField] private TMP_Text setReading;
        [Tooltip("조절해야 할 때 실내 온도가 깜빡이는 간격(초)")]
        [SerializeField, Min(0.05f)] private float blinkSeconds = 0.4f;
        [Tooltip("맞춘 뒤 돌아온 실내 온도를 보여 주는 시간(초)")]
        [SerializeField, Min(0f)] private float doneSeconds = 3f;

        private int setTemperature;
        private bool pending;
        private float doneLeft;
        private float confirmLeft;

        public ScreenRoom Room => room;
        /// <summary>조절해야 하는 때에만 버튼이 눌린다.</summary>
        public bool CanAdjust => pending;

        private void Start()
        {
            setTemperature = checks.Settings.DefaultSetTemperature;
            ShowSet();
            roomReading.text = Hidden;
        }

        /// <summary>설정 온도를 바꾼다. 관 온도에는 누르기를 멈춘 뒤 반영한다.</summary>
        public void Adjust(int step)
        {
            if (!CanAdjust) return;

            var settings = checks.Settings;
            setTemperature = Mathf.Clamp(setTemperature + step, settings.MinSetTemperature, settings.MaxSetTemperature);
            ShowSet();
            confirmLeft = settings.ConfirmSeconds;
        }

        private void Update()
        {
            bool needs = checks.NeedsFix(room, CheckKind.Temperature);
            if (needs != pending)
            {
                pending = needs;
                doneLeft = 0f;
                confirmLeft = 0f;
                roomReading.enabled = true;
                if (needs)
                {
                    // 지금 관 온도에 맞춰 두고 거기서부터 올리거나 내리게 한다.
                    setTemperature = Mathf.RoundToInt(room.Temperature);
                    ShowSet();
                    Show(room.Temperature);
                }
                else roomReading.text = Hidden;
            }

            if (confirmLeft > 0f)
            {
                confirmLeft -= Time.deltaTime;
                if (confirmLeft <= 0f) Confirm();
            }

            if (pending) roomReading.enabled = Mathf.Repeat(Time.time, blinkSeconds * 2f) < blinkSeconds * 1.4f;
            else if (doneLeft > 0f)
            {
                doneLeft -= Time.deltaTime;
                if (doneLeft <= 0f) roomReading.text = Hidden;
            }
        }

        // 평소 범위를 벗어난 값이면 관 온도만 바뀌고 계속 깜빡인다.
        private void Confirm()
        {
            bool done = checks.FixTemperature(room, setTemperature);
            Show(room.Temperature);
            if (!done) return;

            pending = false;
            doneLeft = doneSeconds;
            roomReading.enabled = true;
        }

        private void Show(float temperature) => roomReading.text = temperature.ToString("0.0");

        private void ShowSet() => setReading.text = $"설정 {setTemperature}°C";
    }
}
