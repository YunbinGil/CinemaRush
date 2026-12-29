using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 돌발 이벤트를 일으키고 결과를 정산(<see cref="SettlementManager"/>)에 남긴다. 지금은 영사 고장만 있다.
    /// 상영이 시작될 때 확률로 고장 날 시각을 정하고, 콘솔실 제어판(<see cref="ControlPanelSwitch"/>)이 해결을 알려 온다.
    /// </summary>
    public class IncidentManager : MonoBehaviour
    {
        [SerializeField] private IncidentSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;

        // 고장 날 예정인 회차와 그 시각.
        private readonly Dictionary<ScreeningSession, float> planned = new Dictionary<ScreeningSession, float>();
        private readonly List<ScreeningSession> due = new List<ScreeningSession>();
        private readonly List<Incident> open = new List<Incident>();

        /// <summary>true면 확률로 고장을 정하지 않는다(튜토리얼은 정한 때에 일으킨다).</summary>
        public bool RandomSuspended { get; set; }

        /// <summary>돌발 이벤트가 일어나거나 끝났을 때.</summary>
        public event Action<Incident> Changed;

        private void OnEnable()
        {
            screening.OnScreeningStarted += HandleStarted;
            screening.OnScreeningEnded += HandleEnded;
            gameManager.OnStateChanged += HandleState;
        }

        private void OnDisable()
        {
            screening.OnScreeningStarted -= HandleStarted;
            screening.OnScreeningEnded -= HandleEnded;
            gameManager.OnStateChanged -= HandleState;
        }

        private void Update()
        {
            foreach (var plan in planned)
                if (plan.Key.Clock >= plan.Value) due.Add(plan.Key);
            foreach (var session in due)
            {
                planned.Remove(session);
                Trigger(IncidentType.ProjectorFault, session);
            }
            due.Clear();

            for (int i = open.Count - 1; i >= 0; i--)
                if (open[i].Session.Clock >= open[i].Deadline) Finish(open[i], IncidentState.Missed);
        }

        /// <summary>돌발 이벤트를 바로 일으킨다. 영사 고장은 상영 중인 관 하나를 무작위로 고른다. 일으킬 곳이 없으면 false.</summary>
        public bool Trigger(IncidentType type)
        {
            ScreeningSession picked = null;
            int count = 0;
            foreach (var session in screening.Sessions)
                if (CanFault(session) && Random.Range(0, ++count) == 0) picked = session;
            return picked != null && Trigger(type, picked);
        }

        /// <summary>그 회차에 돌발 이벤트를 일으킨다. 아직 만들지 않은 종류이거나 이미 고장 난 관이면 false.</summary>
        public bool Trigger(IncidentType type, ScreeningSession session)
        {
            if (type != IncidentType.ProjectorFault || !CanFault(session)) return false;

            planned.Remove(session);
            var incident = new Incident(type, session, screening.NumberOf(session.Room), settings.ProjectorFaultLimit);
            open.Add(incident);
            session.Room.SetFaulted(true);
            Changed?.Invoke(incident);
            return true;
        }

        /// <summary>그 관의 영사기를 고친다. 제한 시간을 넘긴 뒤에도 화면은 고칠 수 있다. 고장 나 있지 않으면 false.</summary>
        public bool RepairProjector(ScreenRoom room)
        {
            if (!room.IsFaulted) return false;

            room.SetFaulted(false);
            var incident = open.Find(item => item.Session.Room == room);
            if (incident != null) Finish(incident, IncidentState.Resolved);
            return true;
        }

        /// <summary>그 회차에서 해결을 기다리는 돌발 이벤트. 없으면 null.</summary>
        public Incident OpenFor(ScreeningSession session)
        {
            foreach (var incident in open)
                if (incident.Session == session) return incident;
            return null;
        }

        /// <summary>디버그: 그 관을 상영 중으로 맞추고 영사기를 고장 낸다. 퇴장 중이거나 이미 고장 났으면 false.</summary>
        public bool DebugFault(int room)
        {
            var session = Playing(room) ?? screening.PlayTo(room, 0f);
            return session != null && Trigger(IncidentType.ProjectorFault, session);
        }

        /// <summary>디버그: 그 관의 영사 고장을 곧바로 제한 시각으로 넘긴다. 고장이 없으면 먼저 낸다.</summary>
        public bool DebugMiss(int room)
        {
            var session = Playing(room);
            if (session == null || OpenFor(session) == null)
            {
                if (!DebugFault(room)) return false;
                session = Playing(room);
            }
            return screening.PlayTo(room, OpenFor(session).Deadline) != null;
        }

        private ScreeningSession Playing(int room)
        {
            foreach (var session in screening.Sessions)
                if (session.Room == screening.Rooms[room] && session.Phase == SessionPhase.Screening) return session;
            return null;
        }

        private static bool CanFault(ScreeningSession session) =>
            session.Phase == SessionPhase.Screening && !session.Room.IsFaulted;

        private void HandleStarted(ScreeningSession session)
        {
            if (!RandomSuspended && Random.value < balance.ProjectorFaultChance) planned[session] = settings.PickProjectorFaultTime();
        }

        // 고치기 전에 상영이 끝나면 방치로 본다. 다음 회차는 정상 화면으로 시작한다.
        private void HandleEnded(ScreeningSession session)
        {
            planned.Remove(session);
            var incident = OpenFor(session);
            if (incident != null) Finish(incident, IncidentState.Missed);
            session.Room.SetFaulted(false);
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            planned.Clear();
            open.Clear();
            foreach (var room in screening.Rooms) room.SetFaulted(false);
        }

        private void Finish(Incident incident, IncidentState result)
        {
            bool resolved = result == IncidentState.Resolved;
            open.Remove(incident);
            incident.State = result;
            settlement.RecordIncident(incident.Type, resolved,
                resolved ? balance.ProjectorFixedStars : balance.ProjectorMissedStars);
            Changed?.Invoke(incident);
        }
    }
}
