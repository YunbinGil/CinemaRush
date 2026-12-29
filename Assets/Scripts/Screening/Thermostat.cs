using CinemaRush.Data;
using TMPro;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 콘솔실 벽의 관별 에어컨 온도조절기. ▲▼(<see cref="ThermostatButton"/>)로 설정 온도를 바꾼다.
    /// 온도 이상을 맞게 보고하면 실내 온도가 뜨고, 설정 온도를 평소 범위로 맞추면 관 온도가 돌아온다.
    /// 보고 전에는 실내 온도를 감춰 콘솔실에서 답을 알 수 없게 한다.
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

        public ScreenRoom Room => room;

        private void Start()
        {
            setTemperature = checks.Settings.DefaultSetTemperature;
            ShowSet();
            roomReading.text = Hidden;
        }

        /// <summary>설정 온도를 바꾼다. 조절해야 하는 때에 평소 범위에 들면 관 온도가 따라온다.</summary>
        public void Adjust(int step)
        {
            var settings = checks.Settings;
            setTemperature = Mathf.Clamp(setTemperature + step, settings.MinSetTemperature, settings.MaxSetTemperature);
            ShowSet();
            if (!pending || !checks.FixTemperature(room, setTemperature)) return;

            pending = false;
            doneLeft = doneSeconds;
            Show(room.Temperature);
            roomReading.enabled = true;
        }

        private void Update()
        {
            bool needs = checks.NeedsFix(room, CheckKind.Temperature);
            if (needs != pending)
            {
                pending = needs;
                doneLeft = 0f;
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

            if (pending) roomReading.enabled = Mathf.Repeat(Time.time, blinkSeconds * 2f) < blinkSeconds * 1.4f;
            else if (doneLeft > 0f)
            {
                doneLeft -= Time.deltaTime;
                if (doneLeft <= 0f) roomReading.text = Hidden;
            }
        }

        private void Show(float temperature) => roomReading.text = temperature.ToString("0.0");

        private void ShowSet() => setReading.text = $"설정 {setTemperature}°C";
    }
}
