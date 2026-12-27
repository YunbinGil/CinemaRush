using System.Collections.Generic;
using System.Text;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>상영 중 점검의 무전 내용을 화면에 잠깐 띄운다. 무전기를 들고 있지 않아도 보인다.</summary>
    public class ScreeningCheckNotice : MonoBehaviour
    {
        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private HintPopup popup;

        private readonly StringBuilder line = new StringBuilder();

        private void OnEnable()
        {
            checks.Changed += HandleChanged;
            checks.Reported += HandleReported;
            checks.ReportRefused += HandleRefused;
        }

        private void OnDisable()
        {
            checks.Changed -= HandleChanged;
            checks.Reported -= HandleReported;
            checks.ReportRefused -= HandleRefused;
        }

        private void HandleChanged(ScreeningCheck check)
        {
            switch (check.State)
            {
                case CheckState.Requested:
                    popup.Show("무전", $"{check.RoomNumber}관 온도 확인 부탁드립니다");
                    break;
                case CheckState.Measured:
                    popup.Show($"{check.RoomNumber}관 {check.Temperature:0.0}°C · 무전기를 들고 [F]로 보고하세요");
                    break;
                case CheckState.Missed:
                    popup.Show("무전", $"{check.RoomNumber}관 점검 보고가 없었습니다");
                    break;
            }
        }

        private void HandleReported(IReadOnlyList<ScreeningCheck> reported)
        {
            line.Clear();
            foreach (var check in reported) line.Append($"{check.RoomNumber}관 {check.Temperature:0.0}°C, ");
            popup.Show("무전", line.Append("이상 없습니다").ToString());
        }

        private void HandleRefused(ScreeningCheck unmeasured) =>
            popup.Show(unmeasured != null ? $"{unmeasured.RoomNumber}관 온도를 먼저 재세요" : "보고할 점검이 없습니다");
    }
}
