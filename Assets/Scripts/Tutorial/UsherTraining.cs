using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using CinemaRush.Intro;
using CinemaRush.Kitchen;
using CinemaRush.Player;
using CinemaRush.Screening;
using UnityEngine;

namespace CinemaRush.Tutorial
{
    /// <summary>
    /// 2일차 어셔 튜토리얼의 상영 1회를 맡는다. 확률로 일어나는 일을 끄고, 단계가 시키는 때에 상영을 열고
    /// 고장을 내고 끝낸다. 상영 시계는 다음 지시가 올 때까지 기다린다.
    /// </summary>
    public class UsherTraining : MonoBehaviour
    {
        // 입장 시간에는 상영이 시작되지 않게 시작 직전에서 기다린다.
        private const float BeforeStart = -0.01f;

        [SerializeField] private UsherTrainingSettings settings;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private EntryQueue entryQueue;
        [SerializeField] private TicketCheckpoint checkpoint;
        [SerializeField] private ScreeningCheckManager checks;
        [SerializeField] private IncidentManager incidents;
        [SerializeField] private LostCustomerManager lostCustomers;
        [SerializeField] private TicketCustomerManager ticketCustomers;
        [SerializeField] private PopcornComplaintManager popcornComplaints;
        [SerializeField] private DrinkComplaintManager drinkComplaints;
        [SerializeField] private CleaningManager cleaning;
        [SerializeField] private LostItemManager lostItems;
        [SerializeField] private AttendanceMachine machine;
        [SerializeField] private PlayerHands hands;

        private ScreeningSession session;
        private float recheckedAt = -1f;

        public UsherTrainingSettings Settings => settings;
        public ScreenRoom Room => screening.Rooms[settings.Room];

        public bool AtCheckpoint => checkpoint.StaffPresent;
        public bool AllSeated => session != null && entryQueue.AllSeated(session);
        public bool HasTools => Holds<Radio>() && Holds<Thermometer>();
        public bool HasBroom => Holds<Broom>();
        public bool Measured => checks.LastMeasured == Room || Reported;
        public bool Reported =>
            session != null && checks.Find(session) is { State: CheckState.Done or CheckState.Missed };
        public bool TemperatureFixed => Reported && !checks.NeedsFix(Room, CheckKind.Temperature);
        /// <summary>조절한 뒤 다시 잰 지 잠깐 지났는지. 읽을 틈을 두고 다음 일이 일어난다.</summary>
        public bool Rechecked
        {
            get
            {
                if (recheckedAt < 0f && checks.LastMeasured == Room) recheckedAt = Time.time;
                return recheckedAt >= 0f && Time.time - recheckedAt >= settings.FaultDelaySeconds;
            }
        }
        public bool FaultFixed => !Room.IsFaulted;
        public bool SeatsClean
        {
            get
            {
                if (session == null || session.Phase == SessionPhase.Screening) return false;
                leftovers.Clear();
                cleaning.CollectRemaining(Room, leftovers);
                return leftovers.Count == 0;
            }
        }
        public bool LostStored => lostItems.AllHandled;
        public bool DayEnded => gameManager.State != DayState.Open;

        private readonly List<GameObject> leftovers = new List<GameObject>();

        /// <summary>확률로 일어나는 일을 끈다. 영업을 시작하기 전에 부른다.</summary>
        public void Prepare()
        {
            session = null;
            screening.ScheduleSuspended = true;
            // 영업을 열면 입장부터 시작하므로, 상영 시작은 개점에서 입장 시간만큼 뒤다.
            screening.SpecialShow = new ScreeningSchedule.Show
            {
                room = settings.Room,
                movie = settings.Movie,
                startMinute = gameManager.Config.OpenHour * 60 + Mathf.RoundToInt(screening.Entry.OpenBefore),
            };
            entryQueue.Script = settings.Visitors;
            entryQueue.ScriptHint = settings.Hint;
            checks.ScriptedAnomalies = CheckKind.Temperature;
            checks.ScriptedTemperature = settings.Temperature;
            checks.ScriptedRetryHint = settings.ReportHint;
            incidents.RandomSuspended = true;
            lostCustomers.RandomSuspended = true;
            ticketCustomers.RandomSuspended = true;
            popcornComplaints.RandomSuspended = true;
            drinkComplaints.RandomSuspended = true;
            cleaning.Script = settings.Leftovers;
        }

        /// <summary>평소 규칙으로 되돌린다.</summary>
        public void Release()
        {
            if (session != null) session.HoldAt = float.PositiveInfinity;
            session = null;
            screening.ScheduleSuspended = false;
            screening.SpecialShow = null;
            entryQueue.Script = null;
            entryQueue.ScriptHint = null;
            checks.ScriptedAnomalies = null;
            checks.ScriptedTemperature = null;
            checks.ScriptedRetryHint = null;
            incidents.RandomSuspended = false;
            lostCustomers.RandomSuspended = false;
            ticketCustomers.RandomSuspended = false;
            popcornComplaints.RandomSuspended = false;
            drinkComplaints.RandomSuspended = false;
            cleaning.Script = null;
        }

        public void Run(StepAction action)
        {
            switch (action)
            {
                case StepAction.OpenShow:
                    OpenShow();
                    break;
                case StepAction.StartScreening:
                    if (session == null) break;
                    session.HoldAt = checks.Settings.RequestAfter + 1f;
                    JumpToShow(checks.Settings.RequestAfter);
                    screening.PlayTo(settings.Room, checks.Settings.RequestAfter);
                    break;
                case StepAction.AwaitRecheck:
                    recheckedAt = -1f;
                    checks.ForgetMeasurement();
                    break;
                case StepAction.RaiseFault:
                    if (session != null) incidents.Trigger(IncidentType.ProjectorFault, session);
                    break;
                case StepAction.EndShow:
                    if (session == null) break;
                    session.HoldAt = float.PositiveInfinity;
                    JumpToShow(session.Movie.RunMinutes);
                    screening.PlayTo(settings.Room, session.Movie.RunMinutes);
                    break;
                case StepAction.AllowClockOut:
                    machine.ClockOutAllowed = true;
                    break;
            }
        }

        // 일정표에 적힌 시각에 그 일을 하는 것으로 보이게 시계를 맞춘다.
        private void JumpToShow(float afterStart)
        {
            if (screening.SpecialShow is { } show) timeManager.JumpTo(show.startMinute + Mathf.RoundToInt(afterStart));
        }

        // 영업 준비가 없는 날이므로 필수 머신은 켜 주고 영업을 연다.
        private void OpenShow()
        {
            if (gameManager.State == DayState.Prep)
            {
                foreach (var ready in MachineReadyState.Instances)
                    if (ready.RequiredToOpen) ready.PowerOn();
                gameManager.StartDay(skipPrepCheck: true);
            }
            if (!screening.StartNow(settings.Room, settings.Movie)) return;
            session = screening.Current(settings.Room);
            session.HoldAt = BeforeStart;
        }

        /// <summary>디버그: 지금 회차의 점검을 정답으로 보고한다.</summary>
        public void DebugReport() => checks.DebugReport(session);

        /// <summary>디버그: 에어컨을 평소 온도로 맞춘다.</summary>
        public void DebugAdjustTemperature() => checks.FixTemperature(Room, checks.Settings.DefaultSetTemperature);

        /// <summary>디버그: 영사 고장을 고친다.</summary>
        public void DebugRepair() => incidents.RepairProjector(Room);

        /// <summary>디버그: 좌석에 남은 것을 치운다.</summary>
        public void DebugClean() => cleaning.DebugFinish(Room);

        /// <summary>디버그: 분실물을 보관함에 넣는다.</summary>
        public void DebugStore() => lostItems.DebugStoreAll();

        /// <summary>디버그: 퇴근한다.</summary>
        public void DebugClockOut() => gameManager.EndDay();

        /// <summary>아직 남은 청소 거리.</summary>
        public void CollectLeftovers(List<GameObject> into) => cleaning.CollectRemaining(Room, into);

        /// <summary>아직 보관하지 않은 분실물.</summary>
        public void CollectLostItems(List<GameObject> into) => lostItems.CollectUnstored(into);

        private bool Holds<T>() where T : Component
        {
            var main = hands.Inventory.MainSlot;
            var sub = hands.Inventory.SubSlot;
            return main != null && main.View.TryGetComponent(out T _) || sub != null && sub.View.TryGetComponent(out T _);
        }
    }
}
