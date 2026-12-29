using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.UI
{
    /// <summary>
    /// 왼쪽 위에 지금 당장 할 일(입장 확인, 상영 중 점검, 무전 보고, 영사기 수리, 에어컨·화면 조정, 퇴장 청소)을 남은 시간과 함께 띄운다.
    /// 회차 하나에 한 장이며, 회차가 다음 단계로 가면 다른 장이 된다.
    /// </summary>
    public class TaskListUI : MonoBehaviour
    {
        // 씬의 카드와 그 카드가 맡은 일.
        private class Slot
        {
            public TaskCardUI Card;
            public ScreeningSession Session;
            public StaffAction Action;
        }

        [SerializeField] private ScreeningManager screening;
        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private IncidentManager incidents;
        [SerializeField] private CleaningManager cleaning;
        [SerializeField] private GameManager gameManager;
        [Tooltip("한꺼번에 띄울 수 있는 만큼 씬에 둔다")]
        [SerializeField] private TaskCardUI[] cards;
        [SerializeField] private Sprite entranceIcon;
        [SerializeField] private Sprite checkIcon;
        [SerializeField] private Sprite reportIcon;
        [SerializeField] private Sprite repairIcon;
        [SerializeField] private Sprite cleanIcon;

        private Slot[] slots;

        private void Awake()
        {
            slots = new Slot[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                slots[i] = new Slot { Card = cards[i] };
                cards[i].gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            checks.Changed += HandleChanged;
            cleaning.Changed += HandleCleaning;
        }

        private void OnDisable()
        {
            checks.Changed -= HandleChanged;
            cleaning.Changed -= HandleCleaning;
        }

        private void Update()
        {
            foreach (var slot in slots)
            {
                if (slot.Session == null) continue;
                if (IsActive(slot.Session, slot.Action)) ShowTime(slot);
                else
                {
                    slot.Card.Close();
                    slot.Session = null;
                }
            }

            foreach (var session in screening.Sessions)
            {
                TryOpen(session, StaffAction.Entrance);
                TryOpen(session, StaffAction.Check);
                TryOpen(session, StaffAction.Repair);
                TryOpen(session, StaffAction.AirConditioner);
                TryOpen(session, StaffAction.ScreenFix);
            }
            foreach (var job in cleaning.Jobs) TryOpen(job.Session, StaffAction.Exit);
        }

        private void TryOpen(ScreeningSession session, StaffAction action)
        {
            if (!IsActive(session, action)) return;

            Slot free = null;
            foreach (var slot in slots)
            {
                if (slot.Session == session && slot.Action == action) return;
                if (free == null && slot.Card.IsFree) free = slot;
            }
            if (free == null) return;

            free.Session = session;
            free.Action = action;
            free.Card.Open();
            ShowTask(free);
            ShowTime(free);
        }

        private bool IsActive(ScreeningSession session, StaffAction action)
        {
            if (gameManager.State == DayState.Settlement || gameManager.State == DayState.Closing) return false;
            if (action == StaffAction.Entrance)
                return session.Phase == SessionPhase.Entrance && session.Clock >= -screening.Entry.OpenBefore;

            if (action == StaffAction.Exit) return cleaning.OpenFor(session)?.HadMess == true;
            if (action == StaffAction.Repair) return incidents.OpenFor(session) != null;
            if (action == StaffAction.AirConditioner) return (checks.PendingFix(session) & CheckKind.Temperature) != 0;
            if (action == StaffAction.ScreenFix) return (checks.PendingFix(session) & CheckKind.Screen) != 0;

            foreach (var check in checks.Checks)
                if (check.Session == session && check.IsOpen) return true;
            return false;
        }

        // 점검이 측정됨으로 바뀌면 같은 카드가 무전 보고로 바뀐다.
        private void HandleChanged(ScreeningCheck check)
        {
            foreach (var slot in slots)
                if (slot.Session == check.Session && slot.Action == StaffAction.Check) ShowTask(slot);
        }

        private void HandleCleaning(CleaningJob job)
        {
            if (!job.IsOpen) return;
            foreach (var slot in slots)
                if (slot.Session == job.Session && slot.Action == StaffAction.Exit) ShowTask(slot);
        }

        private void ShowTask(Slot slot)
        {
            string room = $"{screening.NumberOf(slot.Session.Room)}관";
            if (slot.Action == StaffAction.Entrance)
            {
                slot.Card.SetTask(entranceIcon, room, "입장 확인");
                return;
            }

            if (slot.Action == StaffAction.Repair)
            {
                slot.Card.SetTask(repairIcon, room, "영사기 복구");
                return;
            }

            if (slot.Action == StaffAction.AirConditioner)
            {
                slot.Card.SetTask(repairIcon, room, "에어컨 조절");
                return;
            }

            if (slot.Action == StaffAction.ScreenFix)
            {
                slot.Card.SetTask(repairIcon, room, "화면 조정");
                return;
            }

            if (slot.Action == StaffAction.Exit)
            {
                slot.Card.SetTask(cleanIcon, room, $"청소 · {cleaning.OpenFor(slot.Session).Remaining}곳 남음");
                return;
            }

            bool requested = false;
            foreach (var check in checks.Checks)
                if (check.Session == slot.Session && check.State == CheckState.Requested) requested = true;
            if (requested) slot.Card.SetTask(checkIcon, room, "확인");
            else slot.Card.SetTask(reportIcon, room, "무전 보고");
        }

        private ScreeningCheck Find(ScreeningSession session)
        {
            foreach (var check in checks.Checks)
                if (check.Session == session) return check;
            return null;
        }

        private void ShowTime(Slot slot)
        {
            var settings = checks.Settings;
            float clock = slot.Session.Clock;
            float left = settings.DeadlineAfter - clock;
            float total = settings.DeadlineAfter - settings.RequestAfter;
            if (slot.Action == StaffAction.Entrance)
            {
                left = -clock;
                total = screening.Entry.OpenBefore;
            }
            else if (slot.Action == StaffAction.Repair)
            {
                var incident = incidents.OpenFor(slot.Session);
                // 상영이 먼저 끝나면 그때가 마감이다.
                left = Mathf.Min(incident.Deadline, slot.Session.Movie.RunMinutes) - clock;
                total = incident.Limit;
            }
            else if (slot.Action == StaffAction.AirConditioner || slot.Action == StaffAction.ScreenFix)
            {
                // 상영이 끝날 때까지 고치면 된다.
                var check = Find(slot.Session);
                left = slot.Session.Movie.RunMinutes - clock;
                total = slot.Session.Movie.RunMinutes - check.ReportedAt;
            }
            else if (slot.Action == StaffAction.Exit)
            {
                var job = cleaning.OpenFor(slot.Session);
                left = cleaning.TimeLeft(job);
                total = job.Limit;
            }
            // 회차 시계는 게임 분이므로 현실 초로 바꾼다.
            float perMinute = gameManager.Config.SecondsPerGameHour / 60f;
            slot.Card.SetTime(left * perMinute, total * perMinute);
        }
    }
}
