using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 하루 상태 머신(Prep → Open → Settlement)과 일차 진행.
    /// 영업 종료 시각은 TimeManager가 알려 주면 자동으로 정산으로 넘어간다.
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
        /// <summary>영업이 끝나 정산에 들어갈 때 호출. 일차를 넘긴다.</summary>
        public event Action<int> OnDayEnded;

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

        /// <summary>Prep → Open. 주문 모니터([F])와 디버그(F5)에서 호출한다. 필수 준비(주문 모니터, 관리 컴퓨터 전원)가 안 되어 있으면 시작하지 않는다.</summary>
        public void StartDay()
        {
            if (!CanTransition(DayState.Open)) return;
            if (prepChecklist != null && !prepChecklist.CanOpen)
            {
                Debug.Log("영업을 시작할 수 없습니다: 켜야 하는 머신이 꺼져 있습니다.", this);
                return;
            }
            timeManager.ResetToOpen();
            SetState(DayState.Open);
            timeManager.Resume();
            OnDayStarted?.Invoke(CurrentDay);
        }

        /// <summary>Settlement → Prep. 다음 날 준비 단계로 넘어간다.</summary>
        public void StartNextDay()
        {
            if (!CanTransition(DayState.Prep)) return;
            CurrentDay++;
            timeManager.ResetToOpen();
            SetState(DayState.Prep);
        }

        /// <summary>마감 시각을 기다리지 않고 오늘을 끝낸다(출근 기계의 퇴근).</summary>
        public void EndDay()
        {
            if (State != DayState.Open) return;
            timeManager.Pause();
            HandleCloseTime();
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
            if (!CanTransition(DayState.Settlement)) return;
            SetState(DayState.Settlement);
            OnDayEnded?.Invoke(CurrentDay);
        }

        private bool CanTransition(DayState next)
        {
            bool allowed = (State, next) switch
            {
                (DayState.Prep, DayState.Open) => true,
                (DayState.Open, DayState.Settlement) => true,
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
