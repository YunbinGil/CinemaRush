using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 상영 중 점검을 진행한다. 상영이 시작되고 얼마 뒤 요청을 내고, 온도 측정과 무전 보고를 받아
    /// 결과를 정산(<see cref="SettlementManager"/>)에 남긴다. 실제 온도는 <see cref="ScreenRoom.Temperature"/>가 갖는다.
    /// </summary>
    public class ScreeningCheckManager : MonoBehaviour
    {
        [SerializeField] private ScreeningCheckSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;

        private readonly List<ScreeningCheck> checks = new List<ScreeningCheck>();
        private readonly List<ScreeningCheck> reported = new List<ScreeningCheck>();

        public ScreeningCheckSettings Settings => settings;
        /// <summary>오늘 시작한 상영의 점검. 끝난 것도 들어 있다.</summary>
        public IReadOnlyList<ScreeningCheck> Checks => checks;

        /// <summary>점검 하나의 상태가 바뀌었을 때.</summary>
        public event Action<ScreeningCheck> Changed;
        /// <summary>한 번의 무전으로 보고한 점검들. 다음 보고 때 같은 목록을 다시 쓰므로 보관하지 않는다.</summary>
        public event Action<IReadOnlyList<ScreeningCheck>> Reported;
        /// <summary>보고할 것이 없는데 무전을 눌렀을 때. 재지 않은 점검이 있으면 그것을, 없으면 null을 준다.</summary>
        public event Action<ScreeningCheck> ReportRefused;
        /// <summary>하루가 바뀌어 점검을 모두 비웠을 때.</summary>
        public event Action Cleared;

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

        private void Start()
        {
            foreach (var room in screening.Rooms) room.Temperature = settings.PickNormalTemperature();
        }

        private void Update()
        {
            foreach (var check in checks)
            {
                float clock = check.Session.Clock;
                if (check.State == CheckState.Waiting && clock >= settings.RequestAfter) SetState(check, CheckState.Requested);
                if (check.IsOpen && clock >= settings.DeadlineAfter) Miss(check);
            }
        }

        /// <summary>
        /// 이 위치에서 온도를 잰다. 상영관 밖이면 false. 요청이 온 관이면 점검도 측정한 것으로 넘어가고,
        /// 다시 재면 온도만 새로 적는다.
        /// </summary>
        public bool TryMeasure(Vector3 position, out float temperature)
        {
            temperature = 0f;
            var room = screening.RoomAt(position);
            if (room == null) return false;

            temperature = room.Temperature;
            foreach (var check in checks)
            {
                if (!check.IsOpen || check.Session.Room != room) continue;
                check.Temperature = temperature;
                SetState(check, CheckState.Measured);
            }
            return true;
        }

        /// <summary>온도를 재고 아직 보고하지 않은 점검이 있는지.</summary>
        public bool CanReport => checks.Exists(check => check.State == CheckState.Measured);

        /// <summary>온도를 잰 점검을 모두 보고한다. 보고할 것이 없으면 false.</summary>
        public bool Report()
        {
            reported.Clear();
            ScreeningCheck unmeasured = null;
            foreach (var check in checks)
            {
                if (check.State == CheckState.Measured) reported.Add(check);
                else if (check.State == CheckState.Requested && unmeasured == null) unmeasured = check;
            }
            if (reported.Count == 0)
            {
                ReportRefused?.Invoke(unmeasured);
                return false;
            }

            foreach (var check in reported)
            {
                settlement.RecordIncident(IncidentType.ScreeningCheck, true, balance.CheckDoneStars);
                SetState(check, CheckState.Done);
            }
            Reported?.Invoke(reported);
            return true;
        }

        /// <summary>디버그: 그 관을 점검 요청이 오는 시점으로 맞추고 새로 요청한다. 이미 끝난 점검도 다시 연다. 퇴장 중이면 false.</summary>
        public bool DebugRequest(int room)
        {
            var session = screening.PlayTo(room, settings.RequestAfter);
            var check = checks.Find(c => c.Session == session);
            if (check == null) return false;
            SetState(check, CheckState.Requested);
            return true;
        }

        /// <summary>디버그: 그 관의 점검을 요청한 뒤 곧바로 마감 시각으로 넘긴다. 퇴장 중이면 false.</summary>
        public bool DebugMiss(int room) =>
            DebugRequest(room) && screening.PlayTo(room, settings.DeadlineAfter) != null;

        private void HandleStarted(ScreeningSession session)
        {
            session.Room.Temperature = settings.PickNormalTemperature();
            checks.Add(new ScreeningCheck(session, screening.NumberOf(session.Room)));
        }

        // 마감보다 상영이 먼저 끝나면 그때 닫는다. 요청이 오기 전에 끝난 회차는 점검이 없었던 것으로 본다.
        private void HandleEnded(ScreeningSession session)
        {
            for (int i = checks.Count - 1; i >= 0; i--)
            {
                if (checks[i].Session != session) continue;
                if (checks[i].State == CheckState.Waiting) checks.RemoveAt(i);
                else if (checks[i].IsOpen) Miss(checks[i]);
            }
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            checks.Clear();
            Cleared?.Invoke();
        }

        private void Miss(ScreeningCheck check)
        {
            settlement.RecordIncident(IncidentType.ScreeningCheck, false, balance.CheckMissedStars);
            SetState(check, CheckState.Missed);
        }

        private void SetState(ScreeningCheck check, CheckState next)
        {
            check.State = next;
            Changed?.Invoke(check);
        }
    }
}
