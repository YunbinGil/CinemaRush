using System.Collections;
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

        [Tooltip("요청 무전 뒤 이 시간(초) 안에 관에 들어가도 안내로 덮어쓰지 않는다")]
        [SerializeField, Min(0f)] private float requestHoldSeconds = 3f;

        [Tooltip("내 보고 뒤 답신이 올 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float replyDelaySeconds = 2f;

        private readonly StringBuilder line = new StringBuilder();
        private float requestedAt = float.NegativeInfinity;

        private void OnEnable()
        {
            checks.Changed += HandleChanged;
            checks.Reported += HandleReported;
            checks.ReportRefused += HandleRefused;
            checks.ReportRejected += HandleRejected;
        }

        private void OnDisable()
        {
            checks.Changed -= HandleChanged;
            checks.Reported -= HandleReported;
            checks.ReportRefused -= HandleRefused;
            checks.ReportRejected -= HandleRejected;
        }

        private void HandleChanged(ScreeningCheck check)
        {
            switch (check.State)
            {
                case CheckState.Requested:
                    requestedAt = Time.time;
                    popup.Show("무전", lines.CheckRequested(check.RoomNumber));
                    break;
                case CheckState.Observed:
                    // 이미 관 안에서 요청을 받으면 요청 무전을 읽을 수 있게 둔다.
                    if (Time.time - requestedAt < requestHoldSeconds) break;
                    popup.Show($"{check.RoomNumber}관 · 살펴본 뒤 무전기를 들고 [F]로 보고하세요");
                    break;
                case CheckState.Missed:
                    popup.Show("무전", lines.CheckMissed(check.RoomNumber));
                    break;
            }
        }

        private void HandleReported(ScreeningCheck check, CheckKind found)
        {
            popup.Show("무전", found == CheckKind.None
                ? lines.CheckClear(check.RoomNumber) : lines.CheckFound(check.RoomNumber, Names(found)));
            StartCoroutine(Reply(check.RoomNumber, check.Anomalies & ~found, found & ~check.Anomalies));
        }

        // 내 무전을 읽을 틈을 두고 맞았는지 알려 준다.
        private IEnumerator Reply(int room, CheckKind overlooked, CheckKind falseAlarm)
        {
            yield return new WaitForSeconds(replyDelaySeconds);

            string reply = overlooked == CheckKind.None && falseAlarm == CheckKind.None ? lines.ReplyExact(room) : $"{room}관";
            if (overlooked != CheckKind.None) reply += " " + lines.ReplyOverlooked(Names(overlooked));
            if (falseAlarm != CheckKind.None)
                reply += (overlooked != CheckKind.None ? ", " : " ") + lines.ReplyFalseAlarm(Names(falseAlarm));
            popup.Show("무전", reply);
        }

        private string Names(CheckKind kinds)
        {
            line.Clear();
            foreach (var item in checks.Settings.Items)
            {
                if ((kinds & item.kind) == 0) continue;
                if (line.Length > 0) line.Append(", ");
                line.Append(item.label);
            }
            return line.ToString();
        }

        private void HandleRejected(string hint) => popup.Show(hint);

        private void HandleRefused(ScreeningCheck unobserved) =>
            popup.Show(unobserved != null ? $"{unobserved.RoomNumber}관에 먼저 가 보세요" : "보고할 점검이 없습니다");
    }
}
