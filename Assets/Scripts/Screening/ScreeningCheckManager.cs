using System;
using System.Collections.Generic;
using CinemaRush.Core;
using CinemaRush.Data;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CinemaRush.Screening
{
    /// <summary>
    /// 상영 중 점검을 진행한다. 상영이 시작될 때 이상(온도, 화면, 소리)을 정하고, 얼마 뒤 요청을 낸다.
    /// 그 관에 들어가 본 뒤 무전으로 보고(<see cref="Report"/>)하면 결과를 정산(<see cref="SettlementManager"/>)에 남긴다.
    /// 맞게 보고한 온도·화면 이상은 콘솔실에서 고친다(<see cref="Fix"/>). 소리는 보고하면 저절로 멎는다.
    /// </summary>
    public class ScreeningCheckManager : MonoBehaviour
    {
        // 콘솔실에서 고쳐야 하는 종류.
        private const CheckKind Fixable = CheckKind.Temperature | CheckKind.Screen;

        [SerializeField] private ScreeningCheckSettings settings;
        [SerializeField] private BalanceTable balance;
        [SerializeField] private ScreeningManager screening;
        [SerializeField] private SettlementManager settlement;
        [SerializeField] private GameManager gameManager;
        [Tooltip("플레이어 카메라. 관에 들어가 봤는지와 이상한 소리의 크기를 정한다")]
        [SerializeField] private Transform viewer;

        private readonly List<ScreeningCheck> checks = new List<ScreeningCheck>();

        public ScreeningCheckSettings Settings => settings;
        /// <summary>값이 있으면 확률 대신 이 이상으로 상영을 시작한다(튜토리얼).</summary>
        public CheckKind? ScriptedAnomalies { get; set; }
        /// <summary>마지막으로 온도를 잰 관. 아직 재지 않았으면 null.</summary>
        public ScreenRoom LastMeasured { get; private set; }

        /// <summary>다시 재는 것을 확인할 수 있게 마지막 측정 기록을 지운다.</summary>
        public void ForgetMeasurement() => LastMeasured = null;
        /// <summary>오늘 시작한 상영의 점검. 끝난 것도 들어 있다.</summary>
        public IReadOnlyList<ScreeningCheck> Checks => checks;

        /// <summary>점검 하나의 상태가 바뀌었을 때.</summary>
        public event Action<ScreeningCheck> Changed;
        /// <summary>무전으로 보고했을 때. 뒤의 값은 보고한 이상이며 없으면 <see cref="CheckKind.None"/>.</summary>
        public event Action<ScreeningCheck, CheckKind> Reported;
        /// <summary>보고할 것이 없는데 무전을 눌렀을 때. 아직 가 보지 않은 점검이 있으면 그것을, 없으면 null을 준다.</summary>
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
            foreach (var room in screening.Rooms) room.UpdateNoise(viewer.position);
            foreach (var check in checks)
            {
                float clock = check.Session.Clock;
                if (check.State == CheckState.Waiting && clock >= settings.RequestAfter) SetState(check, CheckState.Requested);
                if (check.State == CheckState.Requested && check.Session.Room.Contains(viewer.position))
                    SetState(check, CheckState.Observed);
                if (check.IsOpen && clock >= settings.DeadlineAfter) Miss(check);
            }
        }

        /// <summary>이 위치에서 온도를 잰다. 상영관 밖이면 false.</summary>
        public bool TryMeasure(Vector3 position, out float temperature)
        {
            temperature = 0f;
            var room = screening.RoomAt(position);
            if (room == null) return false;

            temperature = room.Temperature;
            LastMeasured = room;
            return true;
        }

        /// <summary>지금 보고할 점검. 가 본 관이 여럿이면 먼저 시작한 것부터다. 없으면 null.</summary>
        public ScreeningCheck ReportTarget => checks.Find(check => check.State == CheckState.Observed);

        /// <summary><see cref="ReportTarget"/>을 보고한다. 보고할 것이 없으면 false.</summary>
        /// <param name="found">이상이 있다고 고른 것. 이상 없음이면 <see cref="CheckKind.None"/>.</param>
        public bool Report(CheckKind found)
        {
            var check = ReportTarget;
            if (check == null)
            {
                ReportRefused?.Invoke(checks.Find(item => item.State == CheckState.Requested));
                return false;
            }

            // 교육 중에 틀리게 고르면 불이익 없이 알려 주고 다시 보고하게 한다.
            if (ScriptedAnomalies.HasValue && found != check.Anomalies)
            {
                ReportRejected?.Invoke(ScriptedRetryHint);
                return false;
            }

            int overlooked = Count(check.Anomalies & ~found);
            int falseAlarms = Count(found & ~check.Anomalies);
            bool exact = overlooked == 0 && falseAlarms == 0;
            settlement.RecordIncident(IncidentType.ScreeningCheck, exact, exact ? balance.CheckDoneStars
                : overlooked * balance.CheckOverlookedStars + falseAlarms * balance.CheckFalseAlarmStars);

            var confirmed = check.Anomalies & found;
            var room = check.Session.Room;
            if ((confirmed & CheckKind.Sound) != 0) room.SetNoise(null, 0f);
            // 보고 전에 이미 고쳐진 것은 다시 시키지 않는다.
            check.PendingFix = confirmed & Fixable;
            if (!room.IsShaking) check.PendingFix &= ~CheckKind.Screen;
            check.ReportedAt = check.Session.Clock;

            SetState(check, CheckState.Done);
            Reported?.Invoke(check, found);
            return true;
        }

        /// <summary>그 회차에서 고쳐야 하는 것.</summary>
        public CheckKind PendingFix(ScreeningSession session)
        {
            foreach (var check in checks)
                if (check.Session == session) return check.PendingFix;
            return CheckKind.None;
        }

        /// <summary>그 관에서 그 종류를 고쳐야 하는지.</summary>
        public bool NeedsFix(ScreenRoom room, CheckKind kind)
        {
            foreach (var check in checks)
                if (check.Session.Room == room && (check.PendingFix & kind) != 0) return true;
            return false;
        }

        /// <summary>고칠 것이 있으면 관 온도를 설정 온도에 맞춘다. 평소 범위여서 다 고쳤으면 true.</summary>
        public bool FixTemperature(ScreenRoom room, float temperature)
        {
            if (!NeedsFix(room, CheckKind.Temperature)) return false;

            room.Temperature = temperature;
            return settings.IsNormalTemperature(temperature) && Fix(room, CheckKind.Temperature);
        }

        /// <summary>콘솔실에서 고친다. 고칠 것이 없으면 false.</summary>
        public bool Fix(ScreenRoom room, CheckKind kind)
        {
            if (!NeedsFix(room, kind)) return false;

            foreach (var check in checks)
                if (check.Session.Room == room) check.PendingFix &= ~kind;
            if (kind == CheckKind.Screen) room.SetShaking(false);
            return true;
        }

        /// <summary>디버그: 그 관을 점검 요청이 오는 시점으로 맞추고 새로 요청한다. 이미 끝난 점검도 다시 연다. 퇴장 중이면 false.</summary>
        public bool DebugRequest(int room)
        {
            var session = screening.PlayTo(room, settings.RequestAfter);
            var check = checks.Find(item => item.Session == session);
            if (check == null) return false;

            check.PendingFix = CheckKind.None;
            SetState(check, CheckState.Requested);
            return true;
        }

        /// <summary>디버그: 점검을 새로 요청하고 그 관의 이상을 주어진 것으로 바꾼다. 퇴장 중이면 false.</summary>
        public bool DebugAnomaly(int room, CheckKind anomalies)
        {
            if (!DebugRequest(room)) return false;

            var check = checks.FindLast(item => item.Session.Room == screening.Rooms[room]);
            Apply(check, anomalies);
            return true;
        }

        /// <summary>디버그: 그 관의 점검을 요청한 뒤 곧바로 마감 시각으로 넘긴다. 퇴장 중이면 false.</summary>
        public bool DebugMiss(int room) =>
            DebugRequest(room) && screening.PlayTo(room, settings.DeadlineAfter) != null;

        /// <summary>그 회차의 점검. 없으면 null.</summary>
        public ScreeningCheck Find(ScreeningSession session) => checks.Find(check => check.Session == session);

        /// <summary>디버그: 그 회차의 점검을 정답으로 보고한 것으로 한다.</summary>
        public void DebugReport(ScreeningSession session)
        {
            var check = Find(session);
            if (check == null || check.State == CheckState.Done || check.State == CheckState.Missed) return;
            foreach (var other in checks)
                if (other != check && other.State == CheckState.Observed) return;
            SetState(check, CheckState.Observed);
            Report(check.Anomalies);
        }

        /// <summary>정해 둔 이상 온도. 없으면 춥거나 더운 값 중에서 고른다.</summary>
        public float? ScriptedTemperature { get; set; }
        /// <summary>교육 중 틀리게 보고했을 때 알려 줄 말.</summary>
        public string ScriptedRetryHint { get; set; }
        public event Action<string> ReportRejected;

        private void HandleStarted(ScreeningSession session)
        {
            LastMeasured = null;
            var check = new ScreeningCheck(session, screening.NumberOf(session.Room));
            checks.Add(check);

            if (ScriptedAnomalies.HasValue)
            {
                Apply(check, ScriptedAnomalies.Value);
                return;
            }

            var anomalies = CheckKind.None;
            if (Random.value < balance.TemperatureAnomalyChance) anomalies |= CheckKind.Temperature;
            if (Random.value < balance.ScreenAnomalyChance) anomalies |= CheckKind.Screen;
            if (Random.value < balance.SoundAnomalyChance) anomalies |= CheckKind.Sound;
            Apply(check, anomalies);
        }

        private void Apply(ScreeningCheck check, CheckKind anomalies)
        {
            check.Anomalies = anomalies;
            var room = check.Session.Room;
            room.Temperature = (anomalies & CheckKind.Temperature) == 0
                ? settings.PickNormalTemperature() : ScriptedTemperature ?? settings.PickAbnormalTemperature();
            room.SetShaking((anomalies & CheckKind.Screen) != 0);
            room.SetNoise((anomalies & CheckKind.Sound) != 0 ? settings.NoiseClip : null, settings.NoiseVolume);
        }

        // 마감보다 상영이 먼저 끝나면 그때 닫는다. 요청이 오기 전에 끝난 회차는 점검이 없었던 것으로 본다.
        private void HandleEnded(ScreeningSession session)
        {
            for (int i = checks.Count - 1; i >= 0; i--)
            {
                var check = checks[i];
                if (check.Session != session) continue;
                if (check.State == CheckState.Waiting) checks.RemoveAt(i);
                else if (check.IsOpen) Miss(check);
                else if (check.PendingFix != CheckKind.None)
                {
                    settlement.RecordIncidentStars(IncidentType.ScreeningCheck,
                        Count(check.PendingFix) * balance.CheckUnfixedStars);
                    check.PendingFix = CheckKind.None;
                }
            }
            Restore(session.Room);
        }

        private void Restore(ScreenRoom room)
        {
            room.Temperature = settings.PickNormalTemperature();
            room.SetShaking(false);
            room.SetNoise(null, 0f);
        }

        private void HandleState(DayState next)
        {
            if (next != DayState.Prep) return;
            checks.Clear();
            foreach (var room in screening.Rooms) Restore(room);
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

        private static int Count(CheckKind kinds)
        {
            int count = 0;
            for (int bits = (int)kinds; bits != 0; bits &= bits - 1) count++;
            return count;
        }
    }
}
