using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 편성표대로 회차를 진행한다. 영업을 시작할 때 그날 회차를 만들고, 게임 시계를 따라
    /// 입장 → 상영 → 퇴장으로 넘기며 조명과 입장 줄을 부른다. 티켓 매출도 여기서 남긴다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class ScreeningManager : MonoBehaviour
    {
        public static ScreeningManager Instance { get; private set; }

        [SerializeField] private ScreeningSchedule schedule;
        [SerializeField] private EntrySettings entry;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private EconomyManager economy;
        [Tooltip("입장 줄은 하나이고 모든 관이 함께 쓴다")]
        [SerializeField] private EntryQueue entryQueue;
        [Tooltip("관 번호 순서")]
        [SerializeField] private ScreenRoom[] rooms;

        private readonly List<ScreeningSession> sessions = new List<ScreeningSession>();

        public EntrySettings Entry => entry;
        public Timetable Timetable { get; private set; }
        public IReadOnlyList<ScreeningSession> Sessions => sessions;
        public IReadOnlyList<ScreenRoom> Rooms => rooms;

        /// <summary>true면 영업을 시작해도 편성표의 회차를 만들지 않는다(튜토리얼).</summary>
        public bool ScheduleSuspended { get; set; }

        /// <summary>편성표를 열지 않는 날에 대신 열 회차. 상영표에 보여 준다.</summary>
        public ScreeningSchedule.Show? SpecialShow { get; set; }

        public event Action<ScreeningSession> OnScreeningStarted;
        public event Action<ScreeningSession> OnScreeningEnded;

        private void Awake()
        {
            Instance = this;
            Timetable = new Timetable(schedule, gameManager.Config.OpenHour * 60, gameManager.Config.CloseHour * 60);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            gameManager.OnStateChanged += HandleState;
            entryQueue.Admitted += HandleAdmitted;
        }

        private void OnDisable()
        {
            gameManager.OnStateChanged -= HandleState;
            entryQueue.Admitted -= HandleAdmitted;
        }

        private void Update()
        {
            float minutes = Time.deltaTime * timeManager.Speed * 60f / gameManager.Config.SecondsPerGameHour;
            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                if (session.Phase == SessionPhase.Done) continue;
                if (session.Manual || timeManager.IsRunning) session.Advance(minutes);
                Progress(session);
            }
        }

        /// <summary>지금 입장 중이거나 다음에 입장하는 회차의 영화 등급. 남은 회차가 없으면 null.</summary>
        public MovieRating? UpcomingRating
        {
            get
            {
                ScreeningSession next = null;
                foreach (var session in sessions)
                {
                    if (session.Phase != SessionPhase.Scheduled && session.Phase != SessionPhase.Entrance) continue;
                    // 상영 시작에 가까울수록 Clock이 크다.
                    if (next == null || session.Clock > next.Clock) next = session;
                }
                return next?.Movie.Rating;
            }
        }

        /// <summary>1부터 센 관 번호.</summary>
        public int NumberOf(ScreenRoom room) => Array.IndexOf(rooms, room) + 1;

        /// <summary>이 위치가 들어 있는 관. 관 밖이면 null.</summary>
        public ScreenRoom RoomAt(Vector3 position)
        {
            foreach (var room in rooms)
                if (room.Contains(position)) return room;
            return null;
        }

        /// <summary>디버그: 그 관에 진행 중인 회차가 없으면 게이트가 열리는 시점부터 하나를 연다.</summary>
        public void StartNow(int room)
        {
            if (schedule.DefaultShows.Length > 0) StartNow(room, schedule.DefaultShows[0].movie);
        }

        /// <summary>디버그: 편성에 있는 청불 영화를 지금 연다. 관이 비어 있지 않거나 청불 편성이 없으면 false.</summary>
        public bool StartAdultNow(int room)
        {
            foreach (var show in schedule.DefaultShows)
                if (show.movie.Rating == MovieRating.Adult) return StartNow(room, show.movie);
            return false;
        }

        public bool StartNow(int room, MovieData movie)
        {
            if (Current(room) != null) return false;

            var session = new ScreeningSession(rooms[room], movie, -entry.OpenBefore, true);
            sessions.Add(session);
            Progress(session);
            return true;
        }

        /// <summary>디버그: 그 관의 회차를 다음 단계로 넘긴다. 없으면 새로 연다. 바뀐 뒤의 회차를 준다.</summary>
        public ScreeningSession Skip(int room)
        {
            var session = Current(room);
            if (session == null)
            {
                StartNow(room);
                return Current(room);
            }

            if (session.Phase == SessionPhase.Entrance) session.Advance(-session.Clock);
            else if (session.Phase == SessionPhase.Screening) session.Advance(session.Movie.RunMinutes - session.Clock);
            Progress(session);
            return session;
        }

        /// <summary>디버그: 그 관을 상영 시작 뒤 <paramref name="clock"/>분으로 맞춘다. 상영 전이면 상영부터 시작한다. 퇴장 중이면 null.</summary>
        public ScreeningSession PlayTo(int room, float clock)
        {
            var session = Current(room) ?? Skip(room);
            if (session?.Phase == SessionPhase.Entrance) Skip(room);
            if (session?.Phase != SessionPhase.Screening) return null;

            session.Advance(clock - session.Clock);
            return session;
        }

        public ScreeningSession Current(int room)
        {
            foreach (var session in sessions)
                if (session.Room == rooms[room] && session.Phase != SessionPhase.Scheduled && session.Phase != SessionPhase.Done)
                    return session;
            return null;
        }

        // 배속이 높으면 한 프레임에 여러 단계를 지날 수 있으므로 차례로 모두 거친다.
        private void Progress(ScreeningSession session)
        {
            if (session.Phase == SessionPhase.Scheduled && session.Clock >= -entry.ArriveBefore)
            {
                session.Phase = SessionPhase.Entrance;
                entryQueue.Open(session);
            }
            if (session.Phase == SessionPhase.Entrance && session.Clock >= 0f)
            {
                session.Phase = SessionPhase.Screening;
                session.Room.SetScreening(true);
                OnScreeningStarted?.Invoke(session);
            }
            if (session.Phase == SessionPhase.Screening && session.Clock >= session.Movie.RunMinutes)
            {
                session.Phase = SessionPhase.Exit;
                session.Room.SetScreening(false);
                entryQueue.Close(session);
                OnScreeningEnded?.Invoke(session);
            }
            if (session.Phase == SessionPhase.Exit && !entryQueue.Has(session)) session.Phase = SessionPhase.Done;
        }

        private void HandleAdmitted(ScreeningSession session, bool paid)
        {
            if (paid) economy.AddIncome(MoneySource.TicketSales, ReputationManager.Instance.TicketPrice(session.Movie.TicketPrice));
        }

        private void HandleState(DayState next)
        {
            if (next == DayState.Open && !ScheduleSuspended)
            {
                // 준비 중에 디버그로 연 회차는 손님이 남아 있으므로 그대로 둔다.
                float now = timeManager.GameMinutes;
                foreach (var show in Timetable.Shows)
                    sessions.Add(new ScreeningSession(rooms[show.room], show.movie, now - show.startMinute, false));
            }
            else if (next == DayState.Prep) Clear();
        }

        private void Clear()
        {
            foreach (var room in rooms) room.SetScreening(false);
            entryQueue.Clear();
            sessions.Clear();
        }
    }
}
