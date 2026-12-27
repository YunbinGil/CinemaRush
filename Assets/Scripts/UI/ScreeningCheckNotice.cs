using System.Collections.Generic;
using System.Text;
using CinemaRush.Data;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>상영 중 점검의 무전 내용을 화면에 잠깐 띄운다. 무전기를 들고 있지 않아도 보인다.</summary>
    public class ScreeningCheckNotice : MonoBehaviour
    {
        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private HintPopup popup;
        [SerializeField] private RadioLines lines;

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
                    popup.Show("무전", lines.CheckRequested(check.RoomNumber, checks.RequestedLabels(check.Session)));
                    break;
                case CheckState.Observed:
                    popup.Show($"{check.RoomNumber}관 {check.Result} · 무전기를 들고 [F]로 보고하세요");
                    break;
                case CheckState.Missed:
                    popup.Show("무전", lines.CheckMissed(check.RoomNumber, check.Label));
                    break;
            }
        }

        private void HandleReported(IReadOnlyList<ScreeningCheck> reported)
        {
            line.Clear();
            // 같은 관의 점검은 이어서 온다. 관 이름은 한 번만 적는다. 예: 1관 22.6°C·소리 정상, 2관 23.1°C
            int room = 0;
            foreach (var check in reported)
            {
                if (check.RoomNumber == room) line.Append('·');
                else line.Append(room == 0 ? "" : ", ").Append(check.RoomNumber).Append("관 ");
                line.Append(check.Result);
                room = check.RoomNumber;
            }
            popup.Show("무전", lines.CheckReported(line.ToString()));
        }

        private void HandleRefused(ScreeningCheck unobserved) =>
            popup.Show(unobserved != null ? $"{unobserved.RoomNumber}관 {unobserved.Label}부터 확인하세요" : "보고할 점검이 없습니다");
    }
}
