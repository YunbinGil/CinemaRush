using System;
using CinemaRush.Data;
using UnityEngine;

namespace CinemaRush.Core
{
    /// <summary>
    /// 게임 시간을 진행하고 분 단위 틱을 통지한다. 수치는 모두 GameConfig에서 읽는다.
    /// 종료 시각에 도달하면 시계를 멈추고 <see cref="OnCloseTimeReached"/>를 한 번 발행한다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        [SerializeField] private GameConfig config;
        [Tooltip("1이면 기본 속도. 디버그와 가속용")]
        [SerializeField, Min(0f)] private float speed = 1f;

        private float gameMinutes;
        private int lastTickMinute;

        /// <summary>현재 게임 시각을 자정부터 흐른 분으로 표현한 값.</summary>
        public float GameMinutes => gameMinutes;
        public int Hour => Mathf.FloorToInt(gameMinutes / 60f);
        public int Minute => Mathf.FloorToInt(gameMinutes) % 60;
        public bool IsRunning { get; private set; }
        public float Speed => speed;
        public int OpenMinutes => config.OpenHour * 60;
        public int CloseMinutes => config.CloseHour * 60;

        /// <summary>정수 분이 바뀔 때마다 그 시각(자정부터 분)을 넘겨 호출한다.</summary>
        public event Action<int> OnMinuteTick;
        /// <summary>종료 시각에 도달했을 때 하루에 한 번 호출한다.</summary>
        public event Action OnCloseTimeReached;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            ResetToOpen();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>시각을 영업 시작 시각으로 되돌리고 멈춘다.</summary>
        public void ResetToOpen()
        {
            IsRunning = false;
            gameMinutes = OpenMinutes;
            lastTickMinute = OpenMinutes;
        }

        /// <summary>현재 시각부터 시계를 흘린다.</summary>
        public void Resume() => IsRunning = true;

        public void Pause() => IsRunning = false;

        /// <summary>
        /// 시계가 멈춘 교육에서 다음 일정의 시각으로 건너뛴다. 지나간 분은 통지하지 않고, 뒤로는 가지 않는다.
        /// </summary>
        public void JumpTo(int minutes)
        {
            gameMinutes = Mathf.Clamp(minutes, gameMinutes, CloseMinutes);
            lastTickMinute = Mathf.FloorToInt(gameMinutes);
        }

        public void SetSpeed(float value) => speed = Mathf.Max(0f, value);

        private void Update()
        {
            if (!IsRunning) return;

            float minutesPerSecond = 60f / config.SecondsPerGameHour;
            gameMinutes = Mathf.Min(gameMinutes + Time.deltaTime * minutesPerSecond * speed, CloseMinutes);

            // 프레임이 길어도 지나간 분을 빠짐없이 통지한다.
            int current = Mathf.FloorToInt(gameMinutes);
            while (lastTickMinute < current)
            {
                lastTickMinute++;
                OnMinuteTick?.Invoke(lastTickMinute);
            }

            if (gameMinutes >= CloseMinutes)
            {
                IsRunning = false;
                OnCloseTimeReached?.Invoke();
            }
        }
    }
}
