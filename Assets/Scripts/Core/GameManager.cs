using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 하루 상태 머신(Prep → Open → Closing → Settlement)과 일차 진행.
    /// 영업 종료 시각이 되면 마감(Closing)으로 넘어가고, 퇴근해야 정산한다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private GameConfig config;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private PrepChecklist prepChecklist;

        public DayState State { get; private set; } = DayState.Prep;
        public int CurrentDay { get; private set; } = 1;
        public GameConfig Config => config;

        /// <summary>상태가 바뀐 직후 호출. 새 상태를 넘긴다.</summary>
        public event Action<DayState> OnStateChanged;
        /// <summary>영업을 시작할 때 호출. 일차를 넘긴다.</summary>
        public event Action<int> OnDayStarted;
        /// <summary>퇴근해 정산에 들어갈 때 호출. 일차를 넘긴다.</summary>
        public event Action<int> OnDayEnded;
        /// <summary>
        /// 정산에 들어가 장부를 닫은 직후 호출. 끝낸 일차를 넘긴다. 일차별 저장(#33)은 여기에 연결한다.
        /// 정산 화면에서 게임을 꺼도 그날은 남으므로, 불러오면 다음 날 준비부터다.
        /// </summary>
        public event Action<int> DaySettled;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            if (timeManager != null) timeManager.OnCloseTimeReached += HandleCloseTime;
        }

        private void OnDisable()
        {
            if (timeManager != null) timeManager.OnCloseTimeReached -= HandleCloseTime;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Prep → Open. 주문 모니터([F])와 디버그(F5)에서 호출한다. 필수 준비(출근, 주문 모니터·관리 컴퓨터 전원)가 안 되어 있으면 시작하지 않는다.
        /// 튜토리얼 연출과 건너뛰기는 skipPrepCheck로 바로 연다.
        /// </summary>
        public void StartDay(bool skipPrepCheck = false)
        {
            if (!CanTransition(DayState.Open)) return;
            if (!skipPrepCheck && prepChecklist != null && !prepChecklist.CanOpen)
            {
                Debug.Log("영업을 시작할 수 없습니다: 출근을 안 찍었거나 켜야 하는 머신이 꺼져 있습니다.", this);
                return;
            }
            timeManager.ResetToOpen();
            SetState(DayState.Open);
            timeManager.Resume();
            OnDayStarted?.Invoke(CurrentDay);
        }

        /// <summary>영업이 끝난 뒤의 퇴근(출근 기계). 정산에 들어간다.</summary>
        public void ClockOut()
        {
            if (State == DayState.Closing) Settle();
        }

        /// <summary>Settlement → Prep. 다음 날 준비 단계로 넘어간다.</summary>
        public void StartNextDay()
        {
            if (!CanTransition(DayState.Prep)) return;
            CurrentDay++;
            timeManager.ResetToOpen();
            SetState(DayState.Prep);
        }

        /// <summary>마감 시각 전에 퇴근해 바로 정산한다(튜토리얼).</summary>
        public void EndDay()
        {
            if (State != DayState.Open) return;
            timeManager.Pause();
            HandleCloseTime();
            ClockOut();
        }

        /// <summary>불러오기: 저장한 일차의 영업 준비부터 시작한다. 준비 단계를 듣는 곳도 다시 알린다.</summary>
        public void RestoreDay(int day)
        {
            CurrentDay = Mathf.Max(1, day);
            timeManager.ResetToOpen();
            SetState(DayState.Prep);
        }

        /// <summary>디버그: 그 일차의 영업 준비 단계로 바로 옮긴다.</summary>
        public void DebugJumpToDay(int day)
        {
            CurrentDay = day;
            timeManager.ResetToOpen();
            SetState(DayState.Prep);
        }

        private void HandleCloseTime()
        {
            if (CanTransition(DayState.Closing)) SetState(DayState.Closing);
        }

        private void Settle()
        {
            if (!CanTransition(DayState.Settlement)) return;
            SetState(DayState.Settlement);
            OnDayEnded?.Invoke(CurrentDay);
            DaySettled?.Invoke(CurrentDay);
        }

        private bool CanTransition(DayState next)
        {
            bool allowed = (State, next) switch
            {
                (DayState.Prep, DayState.Open) => true,
                (DayState.Open, DayState.Closing) => true,
                (DayState.Closing, DayState.Settlement) => true,
                (DayState.Settlement, DayState.Prep) => true,
                _ => false,
            };
            if (!allowed) Debug.LogWarning($"허용되지 않은 상태 전환: {State} → {next}", this);
            return allowed;
        }

        private void SetState(DayState next)
        {
            State = next;
            OnStateChanged?.Invoke(next);
        }
    }
}
